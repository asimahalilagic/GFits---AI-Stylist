import React, { useState, useEffect } from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

interface OutfitRecommendation {
    id: string;
    outfitRequestId: string;
    productIds: string[];
    primaryColors: Array<{ name: string }>;
    score: number;
    createdAt: string;
    explanation?: {
        reasoning: string;
        algorithm: string;
    };
}

export const RecommendationFeed: React.FC = () => {
    const [recommendations, setRecommendations] = useState<OutfitRecommendation[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);

    useEffect(() => {
        fetchRecommendations();
        const interval = setInterval(fetchRecommendations, 3000);
        return () => clearInterval(interval);
    }, []);

    const fetchRecommendations = async () => {
        try {
            const token = localStorage.getItem('token');
            const response = await axios.get(`${API_BASE}/OutfitRecommendations`, {
                headers: token ? { Authorization: `Bearer ${token}` } : {}
            });
            const sorted = (response.data || []).sort((a: OutfitRecommendation, b: OutfitRecommendation) => {
                const dateA = a.createdAt ? new Date(a.createdAt).getTime() : 0;
                const dateB = b.createdAt ? new Date(b.createdAt).getTime() : 0;
                return dateB - dateA;
            });
            setRecommendations(sorted.slice(0, 50));
            setError(null);
        } catch (err: any) {
            console.error('Failed to fetch recommendations', err);
            setError(err.response?.data?.message || 'Failed to load recommendations');
        } finally {
            setLoading(false);
        }
    };

    if (loading && recommendations.length === 0) {
        return (
            <div style={{ padding: '20px', color: '#FFB6C1', textAlign: 'center', fontSize: '16px' }}>
                 Loading agent recommendations...
            </div>
        );
    }

    return (
        <div style={containerStyle}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px' }}>
                <h2 style={{ margin: 0, fontSize: '22px', color: '#FFB6C1', fontWeight: 'bold' }}>AGENT RECOMMENDATION FEED</h2>
                <div style={{ fontSize: '12px', color: '#FFB6C1', fontWeight: '500' }}>
                    Auto-refresh every 3s • {recommendations.length} recommendations
                </div>
            </div>

            {error && (
                <div style={{ padding: '15px', background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)', border: '2px solid #FFB6C1', borderRadius: '15px', marginBottom: '20px', color: '#FFB6C1', fontSize: '13px', fontWeight: '500' }}>
                    {error}
                </div>
            )}

            {recommendations.length === 0 ? (
                <div style={{ padding: '40px', textAlign: 'center', color: '#FFB6C1', fontSize: '16px', fontWeight: '500' }}>
                     No recommendations yet. The agent will generate recommendations as requests are processed.
                </div>
            ) : (
                <div style={feedStyle}>
                    {recommendations.map((rec) => (
                        <div key={rec.id} style={cardStyle}>
                            <div style={headerStyle}>
                                <div style={timestampStyle}>
                                    {rec.createdAt ? (() => {
                                        const date = new Date(rec.createdAt);
                                        return isNaN(date.getTime()) ? 'Invalid date' : date.toLocaleString();
                                    })() : 'No date'}
                                </div>
                                <div style={scoreStyle}>
                                    Score: {(rec.score * 100).toFixed(1)}%
                                </div>
                            </div>

                            <div style={contentStyle}>
                                <div style={sectionStyle}>
                                    <div style={labelStyle}>Products ({rec.productIds.length})</div>
                                    <div style={productIdsStyle}>
                                        {rec.productIds.slice(0, 5).map((id, idx) => (
                                            <span key={idx} style={productIdTagStyle}>
                                                {id.substring(0, 8)}...
                                            </span>
                                        ))}
                                        {rec.productIds.length > 5 && (
                                            <span style={productIdTagStyle}>+{rec.productIds.length - 5}</span>
                                        )}
                                    </div>
                                </div>

                                {rec.primaryColors && rec.primaryColors.length > 0 && (
                                    <div style={sectionStyle}>
                                        <div style={labelStyle}>Colors</div>
                                        <div style={colorsStyle}>
                                            {rec.primaryColors.map((color, idx) => (
                                                <div
                                                    key={idx}
                                                    style={{
                                                        ...colorSwatchStyle,
                                                        background: getColorHex(color.name) || '#333',
                                                        borderColor: getColorHex(color.name) || '#333'
                                                    }}
                                                    title={color.name}
                                                />
                                            ))}
                                        </div>
                                    </div>
                                )}

                                {rec.explanation && (
                                    <div style={sectionStyle}>
                                        <div style={labelStyle}>Reasoning</div>
                                        <div style={reasoningStyle}>
                                            {rec.explanation.reasoning || 'No explanation available'}
                                        </div>
                                        {rec.explanation.algorithm && (
                                            <div style={algorithmStyle}>
                                                Algorithm: {rec.explanation.algorithm}
                                            </div>
                                        )}
                                    </div>
                                )}
                            </div>
                        </div>
                    ))}
                </div>
            )}
        </div>
    );
};

const containerStyle: React.CSSProperties = {
    maxWidth: '1200px',
    margin: '0 auto',
    padding: '20px',
    background: 'transparent'
};

const feedStyle: React.CSSProperties = {
    display: 'flex',
    flexDirection: 'column',
    gap: '15px'
};

const cardStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
    border: '2px solid #FFB6C1',
    borderRadius: '20px',
    padding: '20px',
    transition: 'all 0.3s ease',
    boxShadow: '0 4px 12px rgba(255, 182, 193, 0.2)'
};

const headerStyle: React.CSSProperties = {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: '15px',
    paddingBottom: '15px',
    borderBottom: '2px solid #FFB6C1'
};

const timestampStyle: React.CSSProperties = {
    fontSize: '12px',
    color: '#FFB6C1',
    fontFamily: 'monospace',
    fontWeight: '500'
};

const scoreStyle: React.CSSProperties = {
    fontSize: '13px',
    color: '#fff',
    fontWeight: 'bold',
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    padding: '6px 14px',
    borderRadius: '20px',
    boxShadow: '0 2px 8px rgba(255, 105, 180, 0.3)'
};

const contentStyle: React.CSSProperties = {
    display: 'flex',
    flexDirection: 'column',
    gap: '15px'
};

const sectionStyle: React.CSSProperties = {
    display: 'flex',
    flexDirection: 'column',
    gap: '8px'
};

const labelStyle: React.CSSProperties = {
    fontSize: '11px',
    color: '#FFB6C1',
    textTransform: 'uppercase',
    letterSpacing: '1px',
    fontWeight: 'bold'
};

const productIdsStyle: React.CSSProperties = {
    display: 'flex',
    flexWrap: 'wrap',
    gap: '6px'
};

const productIdTagStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    border: '1px solid #FFB6C1',
    padding: '5px 10px',
    borderRadius: '15px',
    fontSize: '10px',
    fontFamily: 'monospace',
    color: '#8B6F7E',
    fontWeight: '500'
};

const colorsStyle: React.CSSProperties = {
    display: 'flex',
    gap: '8px',
    alignItems: 'center'
};

const colorSwatchStyle: React.CSSProperties = {
    width: '24px',
    height: '24px',
    borderRadius: '4px',
    border: '1px solid #444',
    cursor: 'pointer'
};

const reasoningStyle: React.CSSProperties = {
    fontSize: '13px',
    color: '#8B6F7E',
    lineHeight: '1.6',
    fontStyle: 'italic',
    fontWeight: '500'
};

const algorithmStyle: React.CSSProperties = {
    fontSize: '11px',
    color: '#FFB6C1',
    marginTop: '6px',
    fontWeight: '500'
};

const getColorHex = (colorName: string): string | null => {
    const colorMap: Record<string, string> = {
        'black': '#000000',
        'white': '#FFFFFF',
        'red': '#FF0000',
        'blue': '#0000FF',
        'green': '#008000',
        'yellow': '#FFFF00',
        'orange': '#FFA500',
        'purple': '#800080',
        'pink': '#FFC0CB',
        'brown': '#A52A2A',
        'gray': '#808080',
        'grey': '#808080',
        'navy': '#000080',
        'beige': '#F5F5DC',
        'khaki': '#C3B091',
        'burgundy': '#800020',
        'maroon': '#800000',
        'teal': '#008080',
        'turquoise': '#40E0D0',
        'coral': '#FF7F50',
        'salmon': '#FA8072',
        'lime': '#00FF00',
        'cyan': '#00FFFF',
        'magenta': '#FF00FF',
        'gold': '#FFD700',
        'silver': '#C0C0C0'
    };
    return colorMap[colorName.toLowerCase()] || null;
};
