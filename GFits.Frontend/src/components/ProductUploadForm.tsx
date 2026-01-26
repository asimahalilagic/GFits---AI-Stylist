import React, { useState } from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

interface ProductUploadFormProps {
    onProductAdded: () => void;
    onClose: () => void;
}

export const ProductUploadForm: React.FC<ProductUploadFormProps> = ({ onProductAdded, onClose }) => {
    const [formData, setFormData] = useState({
        name: '',
        brand: '',
        category: 'Tops',
        colors: '',
        styleTags: '',
        trendTags: '',
        imageFile: null as File | null
    });
    const [imagePreview, setImagePreview] = useState<string | null>(null);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState<string | null>(null);

    const categories = ['Tops', 'Bottoms', 'Dresses', 'Shoes', 'Accessories', 'Outerwear'];

    const handleInputChange = (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>) => {
        const { name, value } = e.target;
        setFormData(prev => ({ ...prev, [name]: value }));
    };

    const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
        const file = e.target.files?.[0];
        if (file) {
            setFormData(prev => ({ ...prev, imageFile: file }));

            const reader = new FileReader();
            reader.onloadend = () => {
                setImagePreview(reader.result as string);
            };
            reader.readAsDataURL(file);
        }
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setError(null);
        setLoading(true);

        if (!formData.imageFile) {
            setError('Please select an image file');
            setLoading(false);
            return;
        }

        try {
            const data = new FormData();
            data.append('Name', formData.name);
            data.append('Brand', formData.brand);
            data.append('Category', formData.category);
            if (formData.colors) {
                data.append('Colors', formData.colors);
            }
            if (formData.styleTags) {
                data.append('StyleTags', formData.styleTags);
            }
            if (formData.trendTags) {
                data.append('TrendTags', formData.trendTags);
            }
            data.append('ImageFile', formData.imageFile);

            const token = localStorage.getItem('token');
            if (!token) {
                setError('You must be logged in to upload products. Please sign in first.');
                setLoading(false);
                return;
            }

            const response = await fetch(`${API_BASE}/products/manual`, {
                method: 'POST',
                headers: {
                    'Authorization': `Bearer ${token}`

                },
                body: data
            });

            if (!response.ok) {
                const errorData = await response.json().catch(() => ({ message: `HTTP ${response.status}: ${response.statusText}` }));
                throw {
                    response: {
                        status: response.status,
                        statusText: response.statusText,
                        data: errorData
                    },
                    message: errorData.message || `Request failed with status ${response.status}`
                };
            }

            const responseData = await response.json();
            console.log('Product uploaded successfully:', responseData);

            setFormData({
                name: '',
                brand: '',
                category: 'Tops',
                colors: '',
                styleTags: '',
                trendTags: '',
                imageFile: null
            });
            setImagePreview(null);

            if (onProductAdded) {
                onProductAdded();
            }
            if (onClose) {
                onClose();
            }
        } catch (err: any) {

            console.error('=== PRODUCT UPLOAD ERROR ===');
            console.error('Error object:', err);
            console.error('Error type:', err?.constructor?.name);
            console.error('Error message:', err?.message);
            console.error('Error code:', err?.code);
            console.error('Response status:', err?.response?.status);
            console.error('Response status text:', err?.response?.statusText);
            console.error('Response data:', err?.response?.data);
            console.error('Request URL:', err?.config?.url);
            console.error('Request method:', err?.config?.method);
            console.error('Request headers:', err?.config?.headers);
            console.error('Full error:', JSON.stringify(err, null, 2));
            console.error('============================');

            let errorMessage = 'Failed to upload product. Please try again.';

            if (err.response) {

                const status = err.response.status;
                const data = err.response.data;

                if (status === 401) {
                    errorMessage = 'You must be logged in to upload products. Please sign in first.';
                } else if (status === 400) {
                    errorMessage = data?.message || 'Invalid product data. Please check all required fields.';
                } else if (status === 500) {
                    if (data?.message) {
                        errorMessage = data.message;
                        if (data.details) {
                            errorMessage += ` (${data.details})`;
                        }
                    } else {
                        errorMessage = 'Server error. Please try again later.';
                    }
                } else if (data?.message) {
                    errorMessage = data.message;
                } else if (typeof data === 'string') {
                    errorMessage = data;
                }
            } else if (err.request) {

                errorMessage = 'No response from server. Please check your connection and try again.';
                console.error('No response received. Request:', err.request);
            } else {

                errorMessage = err.message || 'Failed to upload product. Please try again.';
            }

            setError(errorMessage);
        } finally {
            setLoading(false);
        }
    };

    return (
        <div style={overlayStyle} onClick={onClose}>
            <div style={modalStyle} onClick={(e) => e.stopPropagation()}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px', paddingBottom: '15px', borderBottom: '1px solid #333' }}>
                    <h2 style={{ margin: 0, fontSize: '22px', color: '#FFB6C1', fontWeight: 'bold' }}>ADD NEW PRODUCT</h2>
                    <button onClick={onClose} style={closeButtonStyle}>✕</button>
                </div>

                {error && (
                    <div style={{ padding: '12px', marginBottom: '15px', background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)', border: '2px solid #FFB6C1', borderRadius: '15px', color: '#FFB6C1', fontSize: '13px', fontWeight: '500' }}>
                        {error}
                    </div>
                )}

                <form onSubmit={handleSubmit}>
                    <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '15px', marginBottom: '15px' }}>
                        <div>
                            <label style={labelStyle}>Product Name *</label>
                            <input
                                type="text"
                                name="name"
                                value={formData.name}
                                onChange={handleInputChange}
                                required
                                style={inputStyle}
                                placeholder="e.g., Classic White T-Shirt"
                            />
                        </div>

                        <div>
                            <label style={labelStyle}>Brand *</label>
                            <input
                                type="text"
                                name="brand"
                                value={formData.brand}
                                onChange={handleInputChange}
                                required
                                style={inputStyle}
                                placeholder="e.g., Zara, H&M, Mango"
                            />
                        </div>
                    </div>

                    <div style={{ marginBottom: '15px' }}>
                        <label style={labelStyle}>Category *</label>
                        <select
                            name="category"
                            value={formData.category}
                            onChange={handleInputChange}
                            required
                            style={inputStyle}
                        >
                            {categories.map(cat => (
                                <option key={cat} value={cat}>{cat}</option>
                            ))}
                        </select>
                    </div>

                    <div style={{ marginBottom: '15px' }}>
                        <label style={labelStyle}>Colors (comma-separated)</label>
                        <input
                            type="text"
                            name="colors"
                            value={formData.colors}
                            onChange={handleInputChange}
                            style={inputStyle}
                            placeholder="e.g., Red, Blue, White"
                        />
                    </div>

                    <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '15px', marginBottom: '15px' }}>
                        <div>
                            <label style={labelStyle}>Style Tags (comma-separated)</label>
                            <input
                                type="text"
                                name="styleTags"
                                value={formData.styleTags}
                                onChange={handleInputChange}
                                style={inputStyle}
                                placeholder="e.g., Casual, Streetwear"
                            />
                        </div>

                        <div>
                            <label style={labelStyle}>Trend Tags (comma-separated)</label>
                            <input
                                type="text"
                                name="trendTags"
                                value={formData.trendTags}
                                onChange={handleInputChange}
                                style={inputStyle}
                                placeholder="e.g., Spring 2024, Minimalist"
                            />
                        </div>
                    </div>

                    <div style={{ marginBottom: '20px' }}>
                        <label style={labelStyle}>Product Image *</label>
                        <input
                            type="file"
                            accept="image/*"
                            onChange={handleFileChange}
                            required
                            style={inputStyle}
                        />
                        {imagePreview && (
                            <img
                                src={imagePreview}
                                alt="Preview"
                                style={{
                                    width: '100%',
                                    maxHeight: '200px',
                                    objectFit: 'contain',
                                    marginTop: '10px',
                                    borderRadius: '8px',
                                    border: '1px solid #FFB6C1'
                                }}
                            />
                        )}
                    </div>

                    <div style={{ display: 'flex', gap: '10px', justifyContent: 'flex-end' }}>
                        <button
                            type="button"
                            onClick={onClose}
                            style={{
                                padding: '12px 24px',
                                background: 'transparent',
                                border: '2px solid #FFB6C1',
                                borderRadius: '25px',
                                color: '#FFB6C1',
                                cursor: 'pointer',
                                fontSize: '14px',
                                fontWeight: 'bold',
                                transition: 'all 0.3s ease'
                            }}
                        >
                            Cancel
                        </button>
                        <button
                            type="submit"
                            disabled={loading}
                            style={{
                                padding: '12px 24px',
                                background: loading
                                    ? 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)'
                                    : 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
                                border: 'none',
                                borderRadius: '25px',
                                color: '#8B6F7E',
                                cursor: loading ? 'not-allowed' : 'pointer',
                                fontSize: '14px',
                                fontWeight: 'bold',
                                boxShadow: '0 4px 15px rgba(255, 182, 193, 0.3)',
                                transition: 'all 0.3s ease',
                                opacity: loading ? 0.6 : 1
                            }}
                        >
                            {loading ? 'UPLOADING...' : 'UPLOAD PRODUCT'}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};

const overlayStyle: React.CSSProperties = {
    position: 'fixed',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
    background: 'rgba(0, 0, 0, 0.5)',
    display: 'flex',
    justifyContent: 'center',
    alignItems: 'center',
    zIndex: 1000
};

const modalStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)',
    borderRadius: '20px',
    padding: '30px',
    width: '90%',
    maxWidth: '600px',
    maxHeight: '90vh',
    overflowY: 'auto',
    boxShadow: '0 10px 40px rgba(0, 0, 0, 0.3)'
};

const labelStyle: React.CSSProperties = {
    display: 'block',
    marginBottom: '8px',
    color: '#8B6F7E',
    fontSize: '14px',
    fontWeight: '500'
};

const inputStyle: React.CSSProperties = {
    width: '100%',
    padding: '12px',
    border: '2px solid #FFB6C1',
    borderRadius: '12px',
    fontSize: '14px',
    background: 'white',
    color: '#8B6F7E',
    boxSizing: 'border-box'
};

const closeButtonStyle: React.CSSProperties = {
    background: 'transparent',
    border: 'none',
    fontSize: '24px',
    color: '#FFB6C1',
    cursor: 'pointer',
    padding: '0',
    width: '30px',
    height: '30px',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: '50%',
    transition: 'all 0.3s ease'
};