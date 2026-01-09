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
            
            // Create preview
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

            // Get token from localStorage
            const token = localStorage.getItem('token');
            if (!token) {
                setError('You must be logged in to upload products. Please sign in first.');
                setLoading(false);
                return;
            }

            // Don't set Content-Type header manually - let axios set it with boundary
            const response = await axios.post(`${API_BASE}/products/manual`, data, {
                headers: {
                    'Authorization': `Bearer ${token}`
                }
            });

            console.log('Product uploaded successfully:', response.data);

            // Reset form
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
            
            // Notify parent to refresh
            onProductAdded();
            onClose();
        } catch (err: any) {
            console.error('Error uploading product:', err);
            setError(err.response?.data?.message || 'Failed to upload product. Please try again.');
        } finally {
            setLoading(false);
        }
    };

    return (
        <div style={overlayStyle} onClick={onClose}>
            <div style={modalStyle} onClick={(e) => e.stopPropagation()}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px', paddingBottom: '15px', borderBottom: '1px solid #333' }}>
                    <h2 style={{ margin: 0, fontSize: '18px', color: '#00ffcc' }}>ADD NEW PRODUCT</h2>
                    <button onClick={onClose} style={closeButtonStyle}>✕</button>
                </div>

                {error && (
                    <div style={{ padding: '10px', marginBottom: '15px', background: '#3a1111', border: '1px solid #ff4444', borderRadius: '4px', color: '#ff8888', fontSize: '12px' }}>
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
                            style={{ ...inputStyle, padding: '8px' }}
                        />
                        {imagePreview && (
                            <div style={{ marginTop: '10px', width: '200px', height: '200px', borderRadius: '8px', overflow: 'hidden', border: '1px solid #333' }}>
                                <img src={imagePreview} alt="Preview" style={{ width: '100%', height: '100%', objectFit: 'cover' }} />
                            </div>
                        )}
                    </div>

                    <div style={{ display: 'flex', gap: '10px', justifyContent: 'flex-end' }}>
                        <button type="button" onClick={onClose} style={cancelButtonStyle} disabled={loading}>
                            Cancel
                        </button>
                        <button type="submit" style={submitButtonStyle} disabled={loading}>
                            {loading ? 'UPLOADING...' : 'ADD PRODUCT'}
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
    background: 'rgba(0, 0, 0, 0.8)',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    zIndex: 1000,
    padding: '20px'
};

const modalStyle: React.CSSProperties = {
    background: '#111',
    border: '1px solid #333',
    borderRadius: '12px',
    padding: '25px',
    maxWidth: '600px',
    width: '100%',
    maxHeight: '90vh',
    overflowY: 'auto',
    boxShadow: '0 10px 40px rgba(0, 255, 204, 0.1)'
};

const labelStyle: React.CSSProperties = {
    display: 'block',
    fontSize: '11px',
    color: '#888',
    marginBottom: '5px',
    fontWeight: 'bold',
    textTransform: 'uppercase',
    letterSpacing: '0.5px'
};

const inputStyle: React.CSSProperties = {
    width: '100%',
    background: '#1a1a1a',
    border: '1px solid #333',
    color: 'white',
    padding: '10px',
    borderRadius: '4px',
    fontSize: '13px',
    outline: 'none',
    boxSizing: 'border-box'
};

const closeButtonStyle: React.CSSProperties = {
    background: 'transparent',
    border: '1px solid #333',
    color: '#888',
    padding: '5px 10px',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '14px',
    transition: 'all 0.2s ease'
};

const cancelButtonStyle: React.CSSProperties = {
    background: 'transparent',
    border: '1px solid #333',
    color: '#888',
    padding: '10px 20px',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '12px',
    fontWeight: 'bold',
    transition: 'all 0.2s ease'
};

const submitButtonStyle: React.CSSProperties = {
    background: '#00ffcc',
    border: 'none',
    color: '#000',
    padding: '10px 20px',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '12px',
    fontWeight: 'bold',
    transition: 'all 0.2s ease'
};

