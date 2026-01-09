import React, { useState, useEffect } from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

export const RecommendationFeed = () => {
    const [recommendations, setRecommendations] = useState<any[]>([]);

    useEffect(() => {
        const fetch = async () => {
            try {
                const res = await axios.get(`${API_BASE}/outfitrecommendations`);
                setRecommendations(res.data);
            } catch (err) {
                console.error(err);
            }
        };
        fetch();
        const interval = setInterval(fetch, 3000); // Poll every 3s
        return () => clearInterval(interval);
    }, []);

    return (
        <div style={{ maxWidth: '800px', margin: '0 auto' }}>
            <h2 style={{ fontSize: '18px', color: '#888', marginBottom: '30px' }}>[ SENSE • THINK • ACT ] LIVE LOG</h2>
            <div style={{ display: 'flex', flexDirection: 'column', gap: '20px' }}>
                {recommendations.length === 0 && <div style={{ color: '#444', textAlign: 'center' }}>WAITING FOR AGENT STIMULI...</div>}
                {recommendations.map(rec => (
                    <div key={rec.id} style={cardStyle}>
                        <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '15px' }}>
                            <span style={{ fontSize: '12px', color: '#00ffcc', fontWeight: 'bold' }}>RECOMMENDATION #{rec.id.slice(0, 8)}</span>
                            <span style={{ fontSize: '10px', color: '#444' }}>{new Date(rec.createdAt).toLocaleTimeString()}</span>
                        </div>
                        <div style={{ display: 'flex', gap: '20px' }}>
                            <div style={{ flex: 1 }}>
                                <div style={{ fontSize: '14px', marginBottom: '8px' }}>Products Curated:</div>
                                <div style={{ display: 'flex', gap: '10px' }}>
                                    {rec.productIds?.map((id: string) => (
                                        <div key={id} style={productCircleStyle}>P</div>
                                    ))}
                                </div>
                            </div>
                            <div style={{ width: '100px', textAlign: 'right' }}>
                                <div style={{ fontSize: '10px', color: '#888' }}>STYLE SCORE</div>
                                <div style={{ fontSize: '24px', fontWeight: 'bold' }}>{rec.score}%</div>
                            </div>
                        </div>
                    </div>
                ))}
            </div>
        </div>
    );
};

const cardStyle: React.CSSProperties = {
    background: '#111',
    borderLeft: '4px solid #00ffcc',
    padding: '20px',
    borderRadius: '8px'
};

const productCircleStyle: React.CSSProperties = {
    width: '40px',
    height: '40px',
    borderRadius: '20px',
    background: '#1a1a1a',
    border: '1px solid #333',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    fontSize: '10px',
    color: '#00ffcc'
};
