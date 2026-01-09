import React, { useState, useEffect } from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

interface MyOutfitsViewProps {
    userId?: string;
    token: string;
    refreshTrigger?: any; // Add refresh trigger prop
}

export const MyOutfitsView: React.FC<MyOutfitsViewProps> = ({ userId, token, refreshTrigger }) => {
    const [outfits, setOutfits] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);
    const [selectedOutfit, setSelectedOutfit] = useState<any | null>(null);
    const [styleFilter, setStyleFilter] = useState<string>('all');
    const [availableStyles, setAvailableStyles] = useState<string[]>([]);

    useEffect(() => {
        fetchOutfits();
    }, [userId, token, refreshTrigger]); // Add refreshTrigger to dependencies

    const fetchOutfits = async () => {
        try {
            setLoading(true);
            const response = await axios.get(`${API_BASE}/outfits`, {
                headers: { Authorization: `Bearer ${token}` }
            });
            const fetchedOutfits = response.data || [];
            setOutfits(fetchedOutfits);
            
            // Extract all unique style tags from outfits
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
        return <div style={{ textAlign: 'center', padding: '40px', color: '#888' }}>Loading outfits...</div>;
    }

    // Filter outfits by style tag
    const filteredOutfits = styleFilter === 'all' 
        ? outfits 
        : outfits.filter((outfit: any) => 
            outfit.products?.some((product: any) => 
                product.styleTags?.includes(styleFilter)
            )
        );

    if (outfits.length === 0) {
        return (
            <div style={{ textAlign: 'center', padding: '40px', color: '#888' }}>
                <div style={{ fontSize: '14px', marginBottom: '10px' }}>No saved outfits yet</div>
                <div style={{ fontSize: '11px', color: '#666' }}>Accept recommendations to save them here</div>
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
                    {/* Style Filter */}
                    {availableStyles.length > 1 && (
                        <div style={{ marginBottom: '20px', display: 'flex', gap: '10px', alignItems: 'center', flexWrap: 'wrap' }}>
                            <div style={{ fontSize: '11px', color: '#888', marginRight: '10px' }}>FILTER BY STYLE:</div>
                            {availableStyles.map((style) => (
                                <button
                                    key={style}
                                    onClick={() => setStyleFilter(style)}
                                    style={{
                                        padding: '6px 12px',
                                        background: styleFilter === style ? '#00ffcc' : '#1a1a1a',
                                        color: styleFilter === style ? '#000' : '#888',
                                        border: `1px solid ${styleFilter === style ? '#00ffcc' : '#333'}`,
                                        borderRadius: '4px',
                                        cursor: 'pointer',
                                        fontSize: '10px',
                                        fontWeight: styleFilter === style ? 'bold' : 'normal',
                                        textTransform: 'uppercase'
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
                                background: '#1a1a1a',
                                border: '1px solid #333',
                                borderRadius: '8px',
                                padding: '15px',
                                cursor: 'pointer',
                                transition: 'all 0.2s ease'
                            }}
                            onMouseEnter={(e) => {
                                e.currentTarget.style.borderColor = '#00ffcc';
                                e.currentTarget.style.transform = 'translateY(-2px)';
                            }}
                            onMouseLeave={(e) => {
                                e.currentTarget.style.borderColor = '#333';
                                e.currentTarget.style.transform = 'none';
                            }}
                        >
                            <div style={{ fontSize: '12px', fontWeight: 'bold', marginBottom: '10px', color: '#00ffcc' }}>
                                {outfit.name || 'Untitled Outfit'}
                            </div>
                            
                            {/* All product images in a row */}
                            <div style={{ display: 'flex', gap: '8px', marginBottom: '10px', overflowX: 'auto', paddingBottom: '5px' }}>
                                {outfit.products?.map((product: any, idx: number) => (
                                    <div key={idx} style={{ minWidth: '80px', height: '100px', background: '#0a0a0a', borderRadius: '4px', overflow: 'hidden', flexShrink: 0 }}>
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
                            
                            <div style={{ fontSize: '9px', color: '#666', marginBottom: '10px', lineHeight: '1.4' }}>
                                <div>{outfit.products?.length || 0} items</div>
                                <div style={{ color: '#888', marginTop: '2px' }}>
                                    Created: {new Date(outfit.savedAt || outfit.SavedAt).toLocaleDateString('en-US', { 
                                        year: 'numeric', 
                                        month: 'short', 
                                        day: 'numeric',
                                        hour: '2-digit',
                                        minute: '2-digit'
                                    })}
                                </div>
                                {(outfit.lastWornAt || outfit.LastWornAt) && (
                                    <div style={{ color: '#00ffcc', marginTop: '2px' }}>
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
                        <div style={{ textAlign: 'center', padding: '40px', color: '#888' }}>
                            <div style={{ fontSize: '14px', marginBottom: '10px' }}>No outfits match the selected style filter</div>
                            <button 
                                onClick={() => setStyleFilter('all')}
                                style={{
                                    padding: '8px 16px',
                                    background: '#00ffcc',
                                    color: '#000',
                                    border: 'none',
                                    borderRadius: '4px',
                                    cursor: 'pointer',
                                    fontSize: '11px',
                                    fontWeight: 'bold'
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
                <h3 style={{ margin: 0, fontSize: '16px', color: '#00ffcc' }}>{outfit.name || 'Outfit Details'}</h3>
                <div>
                    <button 
                        onClick={confirmOutfit} 
                        disabled={confirming || outfit.lastWornAt || outfit.LastWornAt}
                        style={{
                            ...feedbackButtonStyle, 
                            marginRight: '10px', 
                            background: (outfit.lastWornAt || outfit.LastWornAt) ? '#333' : '#00ffcc', 
                            color: (outfit.lastWornAt || outfit.LastWornAt) ? '#666' : '#000',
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

            {/* Outfit creation date */}
            <div style={{ marginBottom: '20px', padding: '12px', background: '#1a1a1a', borderRadius: '6px', border: '1px solid #333' }}>
                <div style={{ fontSize: '10px', color: '#888', marginBottom: '5px' }}>OUTFIT CREATED</div>
                <div style={{ fontSize: '12px', color: '#00ffcc' }}>
                    {new Date(outfit.savedAt || outfit.SavedAt).toLocaleDateString('en-US', { 
                        year: 'numeric', 
                        month: 'long', 
                        day: 'numeric',
                        hour: '2-digit',
                        minute: '2-digit'
                    })}
                </div>
            </div>

            {/* Products in a row */}
            <div style={{ display: 'flex', gap: '15px', marginBottom: '20px', overflowX: 'auto', paddingBottom: '10px' }}>
                {outfit.products?.map((product: any, idx: number) => (
                    <div key={idx} style={{ minWidth: '200px', background: '#1a1a1a', border: '1px solid #333', borderRadius: '8px', padding: '12px', flexShrink: 0 }}>
                        <div style={{ height: '200px', background: '#0a0a0a', borderRadius: '4px', marginBottom: '10px', overflow: 'hidden' }}>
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
                        <div style={{ fontSize: '11px', fontWeight: 'bold', marginBottom: '5px' }}>{product.name}</div>
                        <div style={{ fontSize: '9px', color: '#00ffcc', marginBottom: '5px' }}>{product.brand} • {product.category}</div>
                        <div style={{ display: 'flex', gap: '4px', flexWrap: 'wrap', marginBottom: '5px' }}>
                            {product.colors?.slice(0, 3).map((c: string, i: number) => (
                                <span key={i} style={{ fontSize: '8px', padding: '2px 6px', background: '#222', color: '#888', borderRadius: '10px' }}>
                                    {c}
                                </span>
                            ))}
                        </div>
                        {product.styleTags && product.styleTags.length > 0 && (
                            <div style={{ display: 'flex', gap: '4px', flexWrap: 'wrap', marginTop: '5px' }}>
                                {product.styleTags.slice(0, 3).map((tag: string, i: number) => (
                                    <span key={i} style={{ fontSize: '8px', padding: '2px 6px', background: '#333', color: '#00ffcc', borderRadius: '10px', border: '1px solid #00ffcc' }}>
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
                        <h3 style={{ margin: '0 0 15px 0', fontSize: '14px', color: '#00ffcc' }}>OUTFIT FEEDBACK</h3>
                        <div style={{ marginBottom: '15px' }}>
                            <label style={{ display: 'block', fontSize: '11px', color: '#888', marginBottom: '5px' }}>Feedback Type</label>
                            <select value={feedbackType} onChange={(e) => setFeedbackType(e.target.value as any)} style={inputStyle}>
                                <option value="Liked">Liked</option>
                                <option value="Disliked">Disliked</option>
                                <option value="Purchased">Purchased</option>
                                <option value="Worn">Worn</option>
                            </select>
                        </div>
                        <div style={{ marginBottom: '15px' }}>
                            <label style={{ display: 'block', fontSize: '11px', color: '#888', marginBottom: '5px' }}>Rating (1-5)</label>
                            <input type="number" min="1" max="5" value={rating} onChange={(e) => setRating(parseInt(e.target.value))} style={inputStyle} />
                        </div>
                        <div style={{ marginBottom: '20px' }}>
                            <label style={{ display: 'block', fontSize: '11px', color: '#888', marginBottom: '5px' }}>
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
    background: 'rgba(0, 0, 0, 0.8)',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    zIndex: 1000
};

const modalStyle: React.CSSProperties = {
    background: '#111',
    border: '1px solid #333',
    borderRadius: '12px',
    padding: '25px',
    width: '100%',
    maxWidth: '400px'
};

const inputStyle: React.CSSProperties = {
    width: '100%',
    padding: '10px',
    background: '#1a1a1a',
    border: '1px solid #333',
    borderRadius: '6px',
    color: '#fff',
    fontSize: '12px',
    boxSizing: 'border-box'
};

const submitButtonStyle: React.CSSProperties = {
    flex: 1,
    padding: '10px',
    background: '#00ffcc',
    color: '#000',
    border: 'none',
    borderRadius: '6px',
    fontSize: '12px',
    fontWeight: 'bold',
    cursor: 'pointer'
};

const cancelButtonStyle: React.CSSProperties = {
    flex: 1,
    padding: '10px',
    background: 'transparent',
    color: '#888',
    border: '1px solid #333',
    borderRadius: '6px',
    fontSize: '12px',
    cursor: 'pointer'
};

const feedbackButtonStyle: React.CSSProperties = {
    background: '#00ffcc',
    color: '#000',
    border: 'none',
    padding: '8px 16px',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '11px',
    fontWeight: 'bold',
    marginRight: '10px'
};

const closeButtonStyle: React.CSSProperties = {
    background: 'transparent',
    border: '1px solid #333',
    color: '#888',
    padding: '5px 10px',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '14px'
};
