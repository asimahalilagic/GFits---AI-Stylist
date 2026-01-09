import React from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

interface StyleRecommendationsProps {
    productId: string;
    onClose: () => void;
    onAccept?: (outfit: any) => void;
}

export const StyleRecommendations: React.FC<StyleRecommendationsProps> = ({ productId, onClose, onAccept }) => {
    const [loading, setLoading] = React.useState(true);
    const [seedProduct, setSeedProduct] = React.useState<any>(null);
    const [recommendations, setRecommendations] = React.useState<any[]>([]);
    const [error, setError] = React.useState<string | null>(null);
    const [showFeedbackModal, setShowFeedbackModal] = React.useState(false);
    const [savedOutfitId, setSavedOutfitId] = React.useState<string | null>(null);
    const [feedbackRating, setFeedbackRating] = React.useState(5);
    const [feedbackComment, setFeedbackComment] = React.useState('');
    const [feedbackType, setFeedbackType] = React.useState<'Liked' | 'Disliked' | 'Purchased' | 'Worn'>('Liked');
    const [submittingFeedback, setSubmittingFeedback] = React.useState(false);
    const [selectedProducts, setSelectedProducts] = React.useState<Set<string>>(new Set()); // Track selected products

    React.useEffect(() => {
        const fetchRecommendations = async () => {
            try {
                setLoading(true);
                setError(null);
                setSelectedProducts(new Set()); // Reset selections when fetching new recommendations
                
                // Get token from localStorage
                const token = localStorage.getItem('token');
                if (!token) {
                    setError('You must be logged in to get styling recommendations. Please sign in first.');
                    setLoading(false);
                    return;
                }
                
                const response = await axios.post(
                    `${API_BASE}/products/${productId}/style-this`, 
                    {},
                    {
                        headers: {
                            'Authorization': `Bearer ${token}`
                        }
                    }
                );
                setSeedProduct(response.data.seedProduct);
                setRecommendations(response.data.recommendedProducts || []);
            } catch (err: any) {
                console.error('Failed to get styling recommendations', err);
                if (err.response?.status === 401) {
                    setError('You must be logged in to get styling recommendations. Please sign in first.');
                } else {
                    setError(err.response?.data?.message || 'Failed to get styling recommendations');
                }
            } finally {
                setLoading(false);
            }
        };

        if (productId) {
            fetchRecommendations();
        }
    }, [productId]);

    if (loading) {
        return (
            <div style={overlayStyle}>
                <div style={modalStyle}>
                    <div style={{ textAlign: 'center', padding: '40px', color: '#888' }}>
                        <div style={{ fontSize: '14px', marginBottom: '10px' }}>AI AGENT ANALYZING...</div>
                        <div style={{ fontSize: '10px', color: '#555' }}>Finding perfect matches...</div>
                    </div>
                </div>
            </div>
        );
    }

    if (error) {
        return (
            <div style={overlayStyle}>
                <div style={modalStyle}>
                    <div style={{ padding: '20px' }}>
                        <h3 style={{ color: '#ff4444', marginBottom: '10px' }}>Error</h3>
                        <p style={{ color: '#888', fontSize: '12px' }}>{error}</p>
                        <button onClick={onClose} style={closeButtonStyle}>Close</button>
                    </div>
                </div>
            </div>
        );
    }

    return (
        <div style={overlayStyle} onClick={onClose}>
            <div style={modalStyle} onClick={(e) => e.stopPropagation()}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px', paddingBottom: '15px', borderBottom: '1px solid #333' }}>
                    <h2 style={{ margin: 0, fontSize: '18px', color: '#00ffcc' }}>STYLE THIS</h2>
                    <button onClick={onClose} style={closeButtonStyle}>✕</button>
                </div>

                {seedProduct && (
                    <div style={{ marginBottom: '30px' }}>
                        <div style={{ fontSize: '12px', color: '#888', marginBottom: '10px' }}>SELECTED ITEM</div>
                        <div style={{ display: 'flex', gap: '15px', alignItems: 'center', background: '#1a1a1a', padding: '15px', borderRadius: '8px' }}>
                            {seedProduct.imageUrl && (
                                <img 
                                    src={seedProduct.imageUrl.startsWith('http://') || seedProduct.imageUrl.startsWith('https://') 
                                        ? seedProduct.imageUrl 
                                        : `http://localhost:5019${seedProduct.imageUrl}`}
                                    alt={seedProduct.name}
                                    style={{ width: '100px', height: '120px', objectFit: 'cover', borderRadius: '4px' }}
                                />
                            )}
                            <div style={{ flex: 1 }}>
                                <div style={{ fontSize: '14px', fontWeight: 'bold', marginBottom: '5px' }}>{seedProduct.name}</div>
                                <div style={{ fontSize: '11px', color: '#00ffcc', marginBottom: '8px' }}>{seedProduct.brand} • {seedProduct.category}</div>
                                <div style={{ display: 'flex', gap: '5px', flexWrap: 'wrap' }}>
                                    {seedProduct.colors?.map((c: string, idx: number) => (
                                        <span key={idx} style={{ fontSize: '9px', padding: '2px 6px', background: '#222', color: '#888', borderRadius: '10px', border: '1px solid #333' }}>
                                            {c}
                                        </span>
                                    ))}
                                </div>
                            </div>
                        </div>
                    </div>
                )}

                <div style={{ marginBottom: '15px' }}>
                    <div style={{ fontSize: '12px', color: '#888', marginBottom: '15px' }}>RECOMMENDED MATCHES</div>
                    {recommendations.length === 0 ? (
                        <div style={{ textAlign: 'center', padding: '40px', color: '#888', fontSize: '12px' }}>
                            No recommendations found. Try a different product.
                        </div>
                    ) : (
                        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(180px, 1fr))', gap: '15px' }}>
                            {recommendations.map((product: any) => {
                                const productId = product.id || product.Id;
                                const isSelected = selectedProducts.has(productId);
                                return (
                                    <div 
                                        key={productId} 
                                        style={{
                                            ...recommendationCardStyle,
                                            border: isSelected ? '2px solid #00ffcc' : '1px solid #333',
                                            background: isSelected ? '#1a2a1a' : '#1a1a1a',
                                            cursor: 'pointer',
                                            position: 'relative',
                                            transition: 'all 0.2s ease'
                                        }}
                                        onClick={() => {
                                            const newSelected = new Set(selectedProducts);
                                            if (isSelected) {
                                                newSelected.delete(productId);
                                            } else {
                                                newSelected.add(productId);
                                            }
                                            setSelectedProducts(newSelected);
                                        }}
                                    >
                                        {/* Checkbox indicator */}
                                        <div style={{
                                            position: 'absolute',
                                            top: '8px',
                                            right: '8px',
                                            width: '24px',
                                            height: '24px',
                                            background: isSelected ? '#00ffcc' : 'rgba(0,0,0,0.5)',
                                            border: '2px solid #00ffcc',
                                            borderRadius: '4px',
                                            display: 'flex',
                                            alignItems: 'center',
                                            justifyContent: 'center',
                                            zIndex: 10
                                        }}>
                                            {isSelected && (
                                                <span style={{ color: '#000', fontSize: '14px', fontWeight: 'bold' }}>✓</span>
                                            )}
                                        </div>
                                        
                                        <div style={{ height: '180px', background: '#1a1a1a', borderRadius: '6px', marginBottom: '10px', overflow: 'hidden' }}>
                                            {product.imageUrl && (
                                                <img 
                                                    src={product.imageUrl.startsWith('http://') || product.imageUrl.startsWith('https://') 
                                                        ? product.imageUrl 
                                                        : `http://localhost:5019${product.imageUrl}`}
                                                    alt={product.name}
                                                    style={{ width: '100%', height: '100%', objectFit: 'cover' }}
                                                    onError={(e) => {
                                                        (e.target as HTMLImageElement).style.display = 'none';
                                                    }}
                                                />
                                            )}
                                        </div>
                                        <div style={{ fontSize: '11px', fontWeight: 'bold', marginBottom: '3px' }}>{product.name}</div>
                                        <div style={{ fontSize: '9px', color: '#00ffcc', marginBottom: '5px' }}>{product.brand} • {product.category}</div>
                                        <div style={{ display: 'flex', gap: '3px', flexWrap: 'wrap' }}>
                                            {product.colors?.slice(0, 2).map((c: string, idx: number) => (
                                                <span key={idx} style={{ fontSize: '8px', padding: '1px 4px', background: '#222', color: '#888', borderRadius: '8px' }}>
                                                    {c}
                                                </span>
                                            ))}
                                        </div>
                                    </div>
                                );
                            })}
                        </div>
                    )}
                </div>

                {recommendations.length > 0 && (
                    <div style={{ marginTop: '25px', paddingTop: '20px', borderTop: '1px solid #333' }}>
                        <div style={{ fontSize: '11px', color: '#888', marginBottom: '15px' }}>
                            {selectedProducts.size === 0 
                                ? 'Select products to create your outfit (click on products to select)' 
                                : `${selectedProducts.size} product${selectedProducts.size === 1 ? '' : 's'} selected`}
                        </div>
                        <div style={{ display: 'flex', gap: '10px', justifyContent: 'flex-end' }}>
                            <button 
                                onClick={async () => {
                                    if (selectedProducts.size === 0) {
                                        alert('Please select at least one product to create an outfit');
                                        return;
                                    }
                                    
                                    try {
                                        const token = localStorage.getItem('token');
                                        if (!token) {
                                            alert('Please sign in to save outfits');
                                            return;
                                        }
                                        
                                        // Use only selected products
                                        const productIds = Array.from(selectedProducts).map(id => id);
                                        const response = await axios.post(
                                            `${API_BASE}/outfits/accept`,
                                            {
                                                seedProductId: seedProduct.id || seedProduct.Id,
                                                productIds: productIds
                                            },
                                            {
                                                headers: { Authorization: `Bearer ${token}` }
                                            }
                                        );
                                        // Show feedback modal immediately after saving
                                        setShowFeedbackModal(true);
                                        setSavedOutfitId(response.data.id);
                                        
                                        // Call onAccept callback after saving (to refresh My Outfits)
                                        if (onAccept) {
                                            onAccept(response.data);
                                        }
                                    } catch (err: any) {
                                        console.error('Failed to save outfit', err);
                                        if (err.response?.status === 401) {
                                            alert('Please sign in to save outfits');
                                        } else {
                                            alert(err.response?.data?.message || 'Failed to save outfit');
                                        }
                                    }
                                }}
                                style={{
                                    ...acceptButtonStyle,
                                    opacity: selectedProducts.size === 0 ? 0.5 : 1,
                                    cursor: selectedProducts.size === 0 ? 'not-allowed' : 'pointer'
                                }}
                                disabled={selectedProducts.size === 0}
                            >
                                ✓ SAVE OUTFIT ({selectedProducts.size} selected)
                            </button>
                        </div>
                    </div>
                )}
            </div>
            
            {/* Feedback Modal */}
            {showFeedbackModal && (
                <div style={overlayStyle} onClick={() => {}}>
                    <div style={modalStyle} onClick={(e) => e.stopPropagation()}>
                        <h3 style={{ margin: '0 0 15px 0', fontSize: '16px', color: '#00ffcc' }}>OUTFIT SAVED! 🎉</h3>
                        <p style={{ fontSize: '12px', color: '#888', marginBottom: '20px' }}>
                            Help AI learn by providing feedback on this outfit recommendation.
                        </p>
                        
                        <div style={{ marginBottom: '15px' }}>
                            <label style={{ display: 'block', fontSize: '11px', color: '#888', marginBottom: '5px' }}>How do you feel about this outfit?</label>
                            <select 
                                value={feedbackType} 
                                onChange={(e) => setFeedbackType(e.target.value as any)} 
                                style={{
                                    width: '100%',
                                    padding: '10px',
                                    background: '#1a1a1a',
                                    border: '1px solid #333',
                                    borderRadius: '6px',
                                    color: '#fff',
                                    fontSize: '12px',
                                    boxSizing: 'border-box'
                                }}
                            >
                                <option value="Liked">👍 Liked</option>
                                <option value="Disliked">👎 Disliked</option>
                                <option value="Purchased">🛒 Purchased</option>
                                <option value="Worn">👕 Worn</option>
                            </select>
                        </div>
                        
                        <div style={{ marginBottom: '15px' }}>
                            <label style={{ display: 'block', fontSize: '11px', color: '#888', marginBottom: '5px' }}>Rating (1-5)</label>
                            <input 
                                type="number" 
                                min="1" 
                                max="5" 
                                value={feedbackRating} 
                                onChange={(e) => setFeedbackRating(parseInt(e.target.value))} 
                                style={{
                                    width: '100%',
                                    padding: '10px',
                                    background: '#1a1a1a',
                                    border: '1px solid #333',
                                    borderRadius: '6px',
                                    color: '#fff',
                                    fontSize: '12px',
                                    boxSizing: 'border-box'
                                }}
                            />
                        </div>
                        
                        <div style={{ marginBottom: '20px' }}>
                            <label style={{ display: 'block', fontSize: '11px', color: '#888', marginBottom: '5px' }}>
                                Comment (optional) - Help AI learn!
                            </label>
                            <textarea 
                                value={feedbackComment} 
                                onChange={(e) => setFeedbackComment(e.target.value)} 
                                placeholder={
                                    feedbackType === 'Disliked' || feedbackRating <= 2
                                        ? "Primjer (BHS): 'Joggers ne ide uz Elegant shirt' ili 'Sport ne idu uz Formal' | Example (EN): 'Joggers doesn't go with Elegant' - AI će naučiti šta ne kombinirati!"
                                        : "Primjer (BHS): 'Joggers ide uz Casual' | Example (EN): 'Joggers goes well with Casual' - AI će naučiti šta kombinirati!"
                                }
                                style={{
                                    width: '100%',
                                    padding: '10px',
                                    background: '#1a1a1a',
                                    border: '1px solid #333',
                                    borderRadius: '6px',
                                    color: '#fff',
                                    fontSize: '12px',
                                    boxSizing: 'border-box',
                                    minHeight: '80px',
                                    fontFamily: 'inherit'
                                }}
                            />
                            {(feedbackType === 'Disliked' || feedbackRating <= 2) && (
                                <div style={{ fontSize: '10px', color: '#00ffcc', marginTop: '5px' }}>
                                    💡 Tip: Napiši šta ne ide zajedno (npr. "Joggers ne ide uz Elegant" ili "Sport ne ide uz Formal")
                                </div>
                            )}
                        </div>
                        
                        <div style={{ display: 'flex', gap: '10px' }}>
                            <button 
                                onClick={async () => {
                                    if (!savedOutfitId) return;
                                    try {
                                        setSubmittingFeedback(true);
                                        const token = localStorage.getItem('token');
                                        await axios.post(
                                            `${API_BASE}/outfits/${savedOutfitId}/feedback`,
                                            {
                                                feedbackType: feedbackType, // Backend will parse string to enum
                                                rating: feedbackRating,
                                                comment: feedbackComment || undefined
                                            },
                                            {
                                                headers: { Authorization: `Bearer ${token}` }
                                            }
                                        );
                                        alert('Thank you! Your feedback helps AI learn and improve recommendations.');
                                        setShowFeedbackModal(false);
                                        onClose();
                                    } catch (err: any) {
                                        console.error('Failed to submit feedback', err);
                                        alert(err.response?.data?.message || 'Failed to submit feedback');
                                    } finally {
                                        setSubmittingFeedback(false);
                                    }
                                }}
                                disabled={submittingFeedback}
                                style={{
                                    flex: 1,
                                    padding: '12px',
                                    background: '#00ffcc',
                                    color: '#000',
                                    border: 'none',
                                    borderRadius: '6px',
                                    fontSize: '12px',
                                    fontWeight: 'bold',
                                    cursor: submittingFeedback ? 'not-allowed' : 'pointer',
                                    opacity: submittingFeedback ? 0.6 : 1
                                }}
                            >
                                {submittingFeedback ? 'SUBMITTING...' : 'SUBMIT FEEDBACK'}
                            </button>
                            <button 
                                onClick={() => {
                                    setShowFeedbackModal(false);
                                    onClose();
                                }}
                                style={{
                                    flex: 1,
                                    padding: '12px',
                                    background: 'transparent',
                                    color: '#888',
                                    border: '1px solid #333',
                                    borderRadius: '6px',
                                    fontSize: '12px',
                                    cursor: 'pointer'
                                }}
                            >
                                SKIP
                            </button>
                        </div>
                    </div>
                </div>
            )}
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
    maxWidth: '900px',
    width: '100%',
    maxHeight: '90vh',
    overflowY: 'auto',
    boxShadow: '0 10px 40px rgba(0, 255, 204, 0.1)'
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

const recommendationCardStyle: React.CSSProperties = {
    background: '#0a0a0a',
    border: '1px solid #222',
    padding: '12px',
    borderRadius: '8px',
    transition: 'transform 0.2s ease',
    cursor: 'pointer'
};

const acceptButtonStyle: React.CSSProperties = {
    background: '#00ffcc',
    color: '#000',
    border: 'none',
    padding: '12px 24px',
    borderRadius: '6px',
    cursor: 'pointer',
    fontSize: '12px',
    fontWeight: 'bold',
    transition: 'all 0.2s ease'
};
