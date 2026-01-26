import React, { useState, useEffect } from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

interface MyOutfitsViewProps {
    userId?: string;
    token: string;
    refreshTrigger?: any;
}

export const MyOutfitsView: React.FC<MyOutfitsViewProps> = ({ userId, token, refreshTrigger }) => {
    const [outfits, setOutfits] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);
    const [selectedOutfit, setSelectedOutfit] = useState<any | null>(null);
    const [styleFilter, setStyleFilter] = useState<string>('all');
    const [availableStyles, setAvailableStyles] = useState<string[]>([]);

    useEffect(() => {
        fetchOutfits();
    }, [userId, token, refreshTrigger]);

    const fetchOutfits = async () => {
        try {
            setLoading(true);
            const response = await axios.get(`${API_BASE}/outfits`, {
                headers: { Authorization: `Bearer ${token}` }
            });
            const fetchedOutfits = response.data || [];
            setOutfits(fetchedOutfits);

            const allStyles = new Set<string>();
            fetchedOutfits.forEach((outfit: any) => {
                outfit.products?.forEach((product: any) => {
                    product.styleTags?.forEach((tag: string) => {
                        if (tag) allStyles.add(tag);
                    });
                });
            });
            setAvailableStyles(['all', ...Array.from(allStyles).sort()]);
        } catch (err: any) {
            console.error('Failed to fetch outfits', err);
            setOutfits([]);
        } finally {
            setLoading(false);
        }
    };

    if (loading) {
        return <div style={{ textAlign: 'center', padding: '40px', color: '#FFB6C1', fontSize: '16px', fontWeight: '500' }}> Loading outfits... </div>;
    }

    const filteredOutfits = styleFilter === 'all'
        ? outfits
        : outfits.filter((outfit: any) =>
            outfit.products?.some((product: any) =>
                product.styleTags?.includes(styleFilter)
            )
        );

    if (outfits.length === 0) {
        return (
            <div style={{ textAlign: 'center', padding: '40px', color: '#FFB6C1' }}>
                <div style={{ fontSize: '18px', marginBottom: '10px', fontWeight: 'bold' }}> No saved outfits yet </div>
                <div style={{ fontSize: '13px', color: '#FFB6C1', fontWeight: '500' }}>Accept recommendations to save them here</div>
            </div>
        );
    }

    return (
        <div>
            {selectedOutfit ? (
                <OutfitDetailView
                    outfit={selectedOutfit}
                    onClose={() => setSelectedOutfit(null)}
                    token={token}
                    onFeedbackSubmitted={fetchOutfits}
                />
            ) : (
                <div>
                    {}
                    {availableStyles.length > 1 && (
                        <div style={{ marginBottom: '20px', display: 'flex', gap: '10px', alignItems: 'center', flexWrap: 'wrap' }}>
                            <div style={{ fontSize: '12px', color: '#FFB6C1', marginRight: '10px', fontWeight: 'bold' }}>FILTER BY STYLE:</div>
                            {availableStyles.map((style) => (
                                <button
                                    key={style}
                                    onClick={() => setStyleFilter(style)}
                                    style={{
                                        padding: '8px 16px',
                                        background: styleFilter === style ? 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)' : 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
                                        color: styleFilter === style ? '#fff' : '#FFB6C1',
                                        border: `2px solid ${styleFilter === style ? '#FFB6C1' : '#FFB6C1'}`,
                                        borderRadius: '20px',
                                        cursor: 'pointer',
                                        fontSize: '11px',
                                        fontWeight: 'bold',
                                        textTransform: 'uppercase',
                                        boxShadow: styleFilter === style ? '0 4px 15px rgba(255, 105, 180, 0.4)' : '0 2px 8px rgba(255, 182, 193, 0.2)',
                                        transition: 'all 0.3s ease'
                                    }}
                                >
                                    {style}
                                </button>
                            ))}
                        </div>
                    )}

                    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(300px, 1fr))', gap: '20px' }}>
                        {filteredOutfits.map((outfit: any) => (
                        <div
                            key={outfit.id}
                            onClick={() => setSelectedOutfit(outfit)}
                            style={{
                                background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
                                border: '2px solid #FFB6C1',
                                borderRadius: '20px',
                                padding: '18px',
                                cursor: 'pointer',
                                transition: 'all 0.3s ease',
                                boxShadow: '0 4px 12px rgba(255, 182, 193, 0.2)'
                            }}
                            onMouseEnter={(e) => {
                                e.currentTarget.style.borderColor = '#FFB6C1';
                                e.currentTarget.style.transform = 'translateY(-4px) scale(1.02)';
                                e.currentTarget.style.boxShadow = '0 8px 20px rgba(255, 105, 180, 0.4)';
                            }}
                            onMouseLeave={(e) => {
                                e.currentTarget.style.borderColor = '#FFB6C1';
                                e.currentTarget.style.transform = 'none';
                                e.currentTarget.style.boxShadow = '0 4px 12px rgba(255, 182, 193, 0.2)';
                            }}
                        >
                            <div style={{ fontSize: '14px', fontWeight: 'bold', marginBottom: '10px', color: '#FFB6C1' }}>
                                {outfit.name || 'Untitled Outfit'}
                            </div>

                            {}
                            <div style={{ display: 'flex', gap: '8px', marginBottom: '10px', overflowX: 'auto', paddingBottom: '5px' }}>
                                {outfit.products?.map((product: any, idx: number) => (
                                    <div key={idx} style={{ minWidth: '80px', height: '100px', background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)', borderRadius: '12px', overflow: 'hidden', flexShrink: 0, border: '2px solid #FFB6C1' }}>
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
                                ))}
                            </div>

                            <div style={{ fontSize: '11px', color: '#8B6F7E', marginBottom: '10px', lineHeight: '1.5', fontWeight: '500' }}>
                                <div>{outfit.products?.length || 0} items</div>
                                <div style={{ color: '#FFB6C1', marginTop: '3px' }}>
                                    Created: {new Date(outfit.savedAt || outfit.SavedAt).toLocaleDateString('en-US', {
                                        year: 'numeric',
                                        month: 'short',
                                        day: 'numeric',
                                        hour: '2-digit',
                                        minute: '2-digit'
                                    })}
                                </div>
                                {(outfit.lastWornAt || outfit.LastWornAt) && (
                                    <div style={{ color: '#FFB6C1', marginTop: '3px', fontWeight: 'bold' }}>
                                        ✓ Confirmed on {new Date(outfit.lastWornAt || outfit.LastWornAt).toLocaleDateString()}
                                    </div>
                                )}
                            </div>
                            <div style={{ display: 'flex', gap: '8px' }}>
                            </div>
                        </div>
                        ))}
                    </div>

                    {filteredOutfits.length === 0 && outfits.length > 0 && (
                        <div style={{ textAlign: 'center', padding: '40px', color: '#FFB6C1' }}>
                            <div style={{ fontSize: '16px', marginBottom: '15px', fontWeight: 'bold' }}> No outfits match the selected style filter </div>
                            <button
                                onClick={() => setStyleFilter('all')}
                                style={{
                                    padding: '12px 24px',
                                    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
                                    color: '#fff',
                                    border: 'none',
                                    borderRadius: '25px',
                                    cursor: 'pointer',
                                    fontSize: '13px',
                                    fontWeight: 'bold',
                                    boxShadow: '0 4px 15px rgba(255, 105, 180, 0.4)',
                                    transition: 'all 0.3s ease'
                                }}
                                onMouseEnter={(e) => {
                                    e.currentTarget.style.transform = 'scale(1.1)';
                                    e.currentTarget.style.boxShadow = '0 6px 20px rgba(255, 105, 180, 0.6)';
                                }}
                                onMouseLeave={(e) => {
                                    e.currentTarget.style.transform = 'scale(1)';
                                    e.currentTarget.style.boxShadow = '0 4px 15px rgba(255, 105, 180, 0.4)';
                                }}
                            >
                                SHOW ALL
                            </button>
                        </div>
                    )}
                </div>
            )}
        </div>
    );
};

const OutfitDetailView: React.FC<{ outfit: any; onClose: () => void; token: string; onFeedbackSubmitted: () => void }> = ({ outfit, onClose, token, onFeedbackSubmitted }) => {
    const [showFeedback, setShowFeedback] = useState(false);
    const [rating, setRating] = useState(5);
    const [comment, setComment] = useState('');
    const [feedbackType, setFeedbackType] = useState<'Liked' | 'Disliked' | 'Purchased' | 'Worn'>('Liked');
    const [submitting, setSubmitting] = useState(false);
    const [confirming, setConfirming] = useState(false);

    const confirmOutfit = async () => {
        try {
            setConfirming(true);
            await axios.post(
                `${API_BASE}/outfits/${outfit.id}/confirm`,
                {},
                {
                    headers: { Authorization: `Bearer ${token}` }
                }
            );
            alert('Outfit confirmed and saved to history! AI will learn from this.');
            onFeedbackSubmitted();
        } catch (err: any) {
            console.error('Failed to confirm outfit', err);
            alert(err.response?.data?.message || 'Failed to confirm outfit');
        } finally {
            setConfirming(false);
        }
    };

    const submitFeedback = async () => {
        try {
            setSubmitting(true);
            await axios.post(
                `${API_BASE}/outfits/${outfit.id}/feedback`,
                {
                    feedbackType: feedbackType,
                    rating: rating,
                    comment: comment || undefined
                },
                {
                    headers: { Authorization: `Bearer ${token}` }
                }
            );
            alert('Feedback submitted! AI will learn from this.');
            setShowFeedback(false);
            onFeedbackSubmitted();
        } catch (err: any) {
            console.error('Failed to submit feedback', err);
            alert(err.response?.data?.message || 'Failed to submit feedback');
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px' }}>
                <h3 style={{ margin: 0, fontSize: '20px', color: '#FFB6C1', fontWeight: 'bold' }}> {outfit.name || 'Outfit Details'} </h3>
                <div>
                    <button
                        onClick={confirmOutfit}
                        disabled={confirming || outfit.lastWornAt || outfit.LastWornAt}
                        style={{
                            ...feedbackButtonStyle,
                            marginRight: '10px',
                            background: (outfit.lastWornAt || outfit.LastWornAt) ? 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)' : 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
                            color: '#fff',
                            opacity: (outfit.lastWornAt || outfit.LastWornAt) ? 0.5 : 1,
                            cursor: (outfit.lastWornAt || outfit.LastWornAt) ? 'not-allowed' : 'pointer'
                        }}
                    >
                        {confirming ? '...' : ((outfit.lastWornAt || outfit.LastWornAt) ? '✓ CONFIRMED' : 'CONFIRM OUTFIT')}
                    </button>
                    <button onClick={() => setShowFeedback(true)} style={feedbackButtonStyle}>GIVE FEEDBACK</button>
                    <button onClick={onClose} style={closeButtonStyle}>✕</button>
                </div>
            </div>

            {}
            <div style={{ marginBottom: '20px', padding: '15px', background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)', borderRadius: '20px', border: '2px solid #FFB6C1', boxShadow: '0 4px 12px rgba(255, 182, 193, 0.2)' }}>
                <div style={{ fontSize: '11px', color: '#FFB6C1', marginBottom: '6px', fontWeight: 'bold' }}>OUTFIT CREATED</div>
                <div style={{ fontSize: '13px', color: '#FFB6C1', fontWeight: '500' }}>
                    {new Date(outfit.savedAt || outfit.SavedAt).toLocaleDateString('en-US', {
                        year: 'numeric',
                        month: 'long',
                        day: 'numeric',
                        hour: '2-digit',
                        minute: '2-digit'
                    })}
                </div>
            </div>

            {}
            <div style={{ display: 'flex', gap: '15px', marginBottom: '20px', overflowX: 'auto', paddingBottom: '10px' }}>
                {outfit.products?.map((product: any, idx: number) => (
                    <div key={idx} style={{ minWidth: '200px', background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)', border: '2px solid #FFB6C1', borderRadius: '20px', padding: '15px', flexShrink: 0, boxShadow: '0 4px 12px rgba(255, 182, 193, 0.2)' }}>
                        <div style={{ height: '200px', background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)', borderRadius: '15px', marginBottom: '10px', overflow: 'hidden', border: '2px solid #FFB6C1' }}>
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
                        <div style={{ fontSize: '12px', fontWeight: 'bold', marginBottom: '5px', color: '#FFB6C1' }}>{product.name}</div>
                        <div style={{ fontSize: '10px', color: '#FFB6C1', marginBottom: '5px', fontWeight: '500' }}>{product.brand} • {product.category}</div>
                        <div style={{ display: 'flex', gap: '4px', flexWrap: 'wrap', marginBottom: '5px' }}>
                            {product.colors?.slice(0, 3).map((c: string, i: number) => (
                                <span key={i} style={{ fontSize: '9px', padding: '3px 8px', background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)', color: '#8B6F7E', borderRadius: '12px', border: '1px solid #FFB6C1', fontWeight: '500' }}>
                                    {c}
                                </span>
                            ))}
                        </div>
                        {product.styleTags && product.styleTags.length > 0 && (
                            <div style={{ display: 'flex', gap: '4px', flexWrap: 'wrap', marginTop: '5px' }}>
                                {product.styleTags.slice(0, 3).map((tag: string, i: number) => (
                                    <span key={i} style={{ fontSize: '9px', padding: '3px 8px', background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)', color: '#8B6F7E', borderRadius: '12px', border: '1px solid #FFB6C1', fontWeight: '500' }}>
                                        {tag}
                                    </span>
                                ))}
                            </div>
                        )}
                    </div>
                ))}
            </div>

            {showFeedback && (
                <div style={overlayStyle} onClick={() => setShowFeedback(false)}>
                    <div style={modalStyle} onClick={(e) => e.stopPropagation()}>
                        <h3 style={{ margin: '0 0 15px 0', fontSize: '18px', color: '#FFB6C1', fontWeight: 'bold' }}>OUTFIT FEEDBACK</h3>
                        <div style={{ marginBottom: '15px' }}>
                            <label style={{ display: 'block', fontSize: '12px', color: '#FFB6C1', marginBottom: '6px', fontWeight: 'bold' }}>Feedback Type</label>
                            <select value={feedbackType} onChange={(e) => setFeedbackType(e.target.value as any)} style={inputStyle}>
                                <option value="Liked">Liked</option>
                                <option value="Disliked">Disliked</option>
                                <option value="Purchased">Purchased</option>
                                <option value="Worn">Worn</option>
                            </select>
                        </div>
                        <div style={{ marginBottom: '15px' }}>
                            <label style={{ display: 'block', fontSize: '12px', color: '#FFB6C1', marginBottom: '6px', fontWeight: 'bold' }}>Rating (1-5)</label>
                            <input type="number" min="1" max="5" value={rating} onChange={(e) => setRating(parseInt(e.target.value))} style={inputStyle} />
                        </div>
                        <div style={{ marginBottom: '20px' }}>
                            <label style={{ display: 'block', fontSize: '12px', color: '#FFB6C1', marginBottom: '6px', fontWeight: 'bold' }}>
                                Comment (optional) - Help AI learn!
                            </label>
                            <textarea
                                value={comment}
                                onChange={(e) => setComment(e.target.value)}
                                placeholder={
                                    feedbackType === 'Disliked' || rating <= 2
                                        ? "Primjer (BHS): 'Joggers ne ide uz Elegant shirt' ili 'Sport ne idu uz Formal' | Example (EN): 'Joggers doesn't go with Elegant' - AI će naučiti šta ne kombinirati!"
                                        : "Primjer (BHS): 'Joggers ide uz Casual' | Example (EN): 'Joggers goes well with Casual' - AI će naučiti šta kombinirati!"
                                }
                                style={{...inputStyle, minHeight: '80px'}}
                            />
                            {(feedbackType === 'Disliked' || rating <= 2) && (
                                <div style={{ fontSize: '10px', color: '#00ffcc', marginTop: '5px' }}>
                                    💡 Tip: Napiši šta ne ide zajedno (npr. "Joggers ne ide uz Elegant" ili "Sport ne ide uz Formal")
                                </div>
                            )}
                        </div>
                        <div style={{ display: 'flex', gap: '10px' }}>
                            <button onClick={submitFeedback} disabled={submitting} style={submitButtonStyle}>
                                {submitting ? '...' : 'SUBMIT'}
                            </button>
                            <button onClick={() => setShowFeedback(false)} style={cancelButtonStyle}>CANCEL</button>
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
    zIndex: 1000
};

const modalStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
    border: '3px solid #FFB6C1',
    borderRadius: '25px',
    padding: '30px',
    width: '100%',
    maxWidth: '400px',
    boxShadow: '0 15px 50px rgba(255, 105, 180, 0.4)'
};

const inputStyle: React.CSSProperties = {
    width: '100%',
    padding: '12px 16px',
    background: '#fff',
    border: '2px solid #FFB6C1',
    borderRadius: '20px',
    color: '#8B6F7E',
    fontSize: '13px',
    boxSizing: 'border-box',
    boxShadow: '0 2px 8px rgba(255, 182, 193, 0.2)',
    outline: 'none'
};

const submitButtonStyle: React.CSSProperties = {
    flex: 1,
    padding: '14px',
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    color: '#fff',
    border: 'none',
    borderRadius: '25px',
    fontSize: '13px',
    fontWeight: 'bold',
    cursor: 'pointer',
    boxShadow: '0 4px 15px rgba(255, 105, 180, 0.4)',
    transition: 'all 0.3s ease'
};

const cancelButtonStyle: React.CSSProperties = {
    flex: 1,
    padding: '14px',
    background: 'transparent',
    color: '#FFB6C1',
    border: '2px solid #FFB6C1',
    borderRadius: '25px',
    fontSize: '13px',
    cursor: 'pointer',
    fontWeight: '500',
    transition: 'all 0.3s ease'
};

const feedbackButtonStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    color: '#fff',
    border: 'none',
    padding: '10px 20px',
    borderRadius: '25px',
    cursor: 'pointer',
    fontSize: '12px',
    fontWeight: 'bold',
    marginRight: '10px',
    boxShadow: '0 4px 15px rgba(255, 105, 180, 0.4)',
    transition: 'all 0.3s ease'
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
