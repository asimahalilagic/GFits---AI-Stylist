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
    const [selectedProducts, setSelectedProducts] = React.useState<Set<string>>(new Set());

    React.useEffect(() => {
        const fetchRecommendations = async () => {
            try {
                setLoading(true);
                setError(null);
                setSelectedProducts(new Set());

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
                    <div style={{ textAlign: 'center', padding: '40px', color: '#FFB6C1' }}>
                        <div style={{ fontSize: '18px', marginBottom: '10px', fontWeight: 'bold' }}>AI AGENT ANALYZING...</div>
                        <div style={{ fontSize: '13px', color: '#FFB6C1', fontWeight: '500' }}>Finding perfect matches...</div>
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
                        <h3 style={{ color: '#FFB6C1', marginBottom: '10px', fontWeight: 'bold' }}>Error</h3>
                        <p style={{ color: '#8B6F7E', fontSize: '13px', fontWeight: '500' }}>{error}</p>
                        <button onClick={onClose} style={closeButtonStyle}>Close</button>
                    </div>
                </div>
            </div>
        );
    }

    return (
        <div style={overlayStyle} onClick={onClose}>
            <div style={modalStyle} onClick={(e) => e.stopPropagation()}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px', paddingBottom: '15px', borderBottom: '2px solid #FFB6C1', background: 'linear-gradient(135deg, #FFC0CB 0%, #FFB6C1 100%)', padding: '20px', borderRadius: '25px 25px 0 0', margin: '-25px -25px 20px -25px' }}>
                    <h2 style={{ margin: 0, fontSize: '22px', color: '#FFB6C1', fontWeight: 'bold' }}>STYLE THIS</h2>
                    <button onClick={onClose} style={closeButtonStyle}>✕</button>
                </div>

                {seedProduct && (
                    <div style={{ marginBottom: '30px' }}>
                        <div style={{ fontSize: '13px', color: '#FFB6C1', marginBottom: '10px', fontWeight: 'bold' }}>SELECTED ITEM</div>
                        <div style={{ display: 'flex', gap: '15px', alignItems: 'center', background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)', padding: '18px', borderRadius: '20px', border: '2px solid #FFB6C1', boxShadow: '0 4px 12px rgba(255, 182, 193, 0.2)' }}>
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
                                <div style={{ fontSize: '15px', fontWeight: 'bold', marginBottom: '5px', color: '#FFB6C1' }}>{seedProduct.name}</div>
                                <div style={{ fontSize: '12px', color: '#FFB6C1', marginBottom: '8px', fontWeight: '500' }}>{seedProduct.brand} • {seedProduct.category}</div>
                                <div style={{ display: 'flex', gap: '5px', flexWrap: 'wrap' }}>
                                    {seedProduct.colors?.map((c: string, idx: number) => (
                                        <span key={idx} style={{ fontSize: '10px', padding: '4px 10px', background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)', color: '#8B6F7E', borderRadius: '15px', border: '1px solid #FFB6C1', fontWeight: '500' }}>
                                            {c}
                                        </span>
                                    ))}
                                </div>
                            </div>
                        </div>
                    </div>
                )}

                <div style={{ marginBottom: '15px' }}>
                    <div style={{ fontSize: '14px', color: '#FFB6C1', marginBottom: '15px', fontWeight: 'bold' }}>RECOMMENDED MATCHES</div>
                    {recommendations.length === 0 ? (
                        <div style={{ textAlign: 'center', padding: '40px', color: '#FFB6C1', fontSize: '14px', fontWeight: '500' }}>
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
                                            border: isSelected ? '3px solid #FFB6C1' : '2px solid #FFB6C1',
                                            background: isSelected ? 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)' : 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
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
                                        {}
                                        <div style={{
                                            position: 'absolute',
                                            top: '8px',
                                            right: '8px',
                                            width: '24px',
                                            height: '24px',
                                            background: isSelected ? '#FFB6C1' : 'rgba(255, 182, 193, 0.5)',
                                            border: '2px solid #FFB6C1',
                                            borderRadius: '4px',
                                            display: 'flex',
                                            alignItems: 'center',
                                            justifyContent: 'center',
                                            zIndex: 10
                                        }}>
                                            {isSelected && (
                                                <span style={{ color: '#fff', fontSize: '14px', fontWeight: 'bold' }}>✓</span>
                                            )}
                                        </div>

                                        <div style={{ height: '180px', background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)', borderRadius: '15px', marginBottom: '10px', overflow: 'hidden', border: '2px solid #FFB6C1' }}>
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
                                        <div style={{ fontSize: '12px', fontWeight: 'bold', marginBottom: '3px', color: '#FFB6C1' }}>{product.name}</div>
                                        <div style={{ fontSize: '10px', color: '#FFB6C1', marginBottom: '5px', fontWeight: '500' }}>{product.brand} • {product.category}</div>
                                        <div style={{ display: 'flex', gap: '3px', flexWrap: 'wrap' }}>
                                            {product.colors?.slice(0, 2).map((c: string, idx: number) => (
                                                <span key={idx} style={{ fontSize: '9px', padding: '3px 8px', background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)', color: '#8B6F7E', borderRadius: '12px', border: '1px solid #FFB6C1', fontWeight: '500' }}>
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
                    <div style={{ marginTop: '25px', paddingTop: '20px', borderTop: '2px solid #FFB6C1' }}>
                        <div style={{ fontSize: '13px', color: '#FFB6C1', marginBottom: '15px', fontWeight: 'bold' }}>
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

                                        setShowFeedbackModal(true);
                                        setSavedOutfitId(response.data.id);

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

            {}
            {showFeedbackModal && (
                <div style={overlayStyle} onClick={() => {}}>
                    <div style={modalStyle} onClick={(e) => e.stopPropagation()}>
                        <h3 style={{ margin: '0 0 15px 0', fontSize: '20px', color: '#FFB6C1', fontWeight: 'bold' }}>OUTFIT SAVED!</h3>
                        <p style={{ fontSize: '13px', color: '#8B6F7E', marginBottom: '20px', fontWeight: '500' }}>
                            Help AI learn by providing feedback on this outfit recommendation.
                        </p>

                        <div style={{ marginBottom: '15px' }}>
                            <label style={{ display: 'block', fontSize: '12px', color: '#FFB6C1', marginBottom: '6px', fontWeight: 'bold' }}>How do you feel about this outfit?</label>
                            <select
                                value={feedbackType}
                                onChange={(e) => setFeedbackType(e.target.value as any)}
                                style={{
                                    width: '100%',
                                    padding: '12px 16px',
                                    background: '#fff',
                                    border: '2px solid #FFB6C1',
                                    borderRadius: '20px',
                                    color: '#8B6F7E',
                                    fontSize: '13px',
                                    boxSizing: 'border-box',
                                    boxShadow: '0 2px 8px rgba(255, 182, 193, 0.2)'
                                }}
                            >
                                <option value="Liked">👍 Liked</option>
                                <option value="Disliked">👎 Disliked</option>
                                <option value="Purchased">🛒 Purchased</option>
                                <option value="Worn">👕 Worn</option>
                            </select>
                        </div>

                        <div style={{ marginBottom: '15px' }}>
                            <label style={{ display: 'block', fontSize: '12px', color: '#FFB6C1', marginBottom: '6px', fontWeight: 'bold' }}>Rating (1-5)</label>
                            <input
                                type="number"
                                min="1"
                                max="5"
                                value={feedbackRating}
                                onChange={(e) => setFeedbackRating(parseInt(e.target.value))}
                                style={{
                                    width: '100%',
                                    padding: '12px 16px',
                                    background: '#fff',
                                    border: '2px solid #FFB6C1',
                                    borderRadius: '20px',
                                    color: '#8B6F7E',
                                    fontSize: '13px',
                                    boxSizing: 'border-box',
                                    boxShadow: '0 2px 8px rgba(255, 182, 193, 0.2)'
                                }}
                            />
                        </div>

                        <div style={{ marginBottom: '20px' }}>
                            <label style={{ display: 'block', fontSize: '12px', color: '#FFB6C1', marginBottom: '6px', fontWeight: 'bold' }}>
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
                                    padding: '12px 16px',
                                    background: '#fff',
                                    border: '2px solid #FFB6C1',
                                    borderRadius: '20px',
                                    color: '#8B6F7E',
                                    fontSize: '13px',
                                    boxSizing: 'border-box',
                                    minHeight: '100px',
                                    fontFamily: 'inherit',
                                    boxShadow: '0 2px 8px rgba(255, 182, 193, 0.2)',
                                    resize: 'vertical'
                                }}
                            />
                            {(feedbackType === 'Disliked' || feedbackRating <= 2) && (
                                <div style={{ fontSize: '11px', color: '#FFB6C1', marginTop: '5px', fontWeight: '500' }}>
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
                                                feedbackType: feedbackType,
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
                                    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
                                    color: '#fff',
                                    border: 'none',
                                    borderRadius: '25px',
                                    boxShadow: '0 4px 15px rgba(255, 105, 180, 0.4)',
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
                                    color: '#FFB6C1',
                                    border: '2px solid #FFB6C1',
                                    borderRadius: '25px',
                                    fontWeight: '500',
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
    background: 'rgba(255, 182, 193, 0.7)',
    backdropFilter: 'blur(5px)',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    zIndex: 1000,
    padding: '20px'
};

const modalStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
    border: '3px solid #FFB6C1',
    borderRadius: '25px',
    padding: '25px',
    maxWidth: '900px',
    width: '100%',
    maxHeight: '90vh',
    overflowY: 'auto',
    boxShadow: '0 15px 50px rgba(255, 105, 180, 0.4)'
};

const closeButtonStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    border: '2px solid #FFB6C1',
    color: '#8B6F7E',
    padding: '8px 14px',
    borderRadius: '20px',
    cursor: 'pointer',
    fontSize: '16px',
    fontWeight: 'bold',
    boxShadow: '0 2px 8px rgba(255, 105, 180, 0.3)',
    transition: 'all 0.3s ease'
};

const recommendationCardStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
    border: '2px solid #FFB6C1',
    padding: '15px',
    borderRadius: '20px',
    transition: 'transform 0.3s ease, box-shadow 0.3s ease',
    cursor: 'pointer',
    boxShadow: '0 4px 12px rgba(255, 182, 193, 0.2)'
};

const acceptButtonStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    color: '#fff',
    border: 'none',
    padding: '14px 28px',
    borderRadius: '25px',
    cursor: 'pointer',
    fontSize: '13px',
    fontWeight: 'bold',
    transition: 'all 0.3s ease',
    boxShadow: '0 4px 15px rgba(255, 105, 180, 0.4)'
};
