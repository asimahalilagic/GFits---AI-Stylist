import React, { useState, useEffect } from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

export const AiLearningStatus: React.FC = () => {
    const [stats, setStats] = useState<any>(null);
    const [loading, setLoading] = useState(true);
    const [training, setTraining] = useState(false);

    useEffect(() => {
        fetchStats();
        const interval = setInterval(fetchStats, 5000);
        return () => clearInterval(interval);
    }, []);

    const fetchStats = async () => {
        try {
            const response = await axios.get(`${API_BASE}/AiLearning/stats`);
            setStats(response.data);
        } catch (err) {
            console.error('Failed to fetch AI learning stats', err);
        } finally {
            setLoading(false);
        }
    };

    const handleTrain = async () => {
        setTraining(true);
        try {
            await axios.post(`${API_BASE}/AiLearning/train`);
            alert('AI Agent training completed!');
            fetchStats();
        } catch (err: any) {
            alert(`Training failed: ${err.response?.data?.message || err.message}`);
        } finally {
            setTraining(false);
        }
    };

    if (loading && !stats) {
        return (
            <div style={{ padding: '20px', color: '#FFB6C1', textAlign: 'center', fontSize: '16px' }}>
                 Loading AI learning status...
            </div>
        );
    }

    return (
        <div style={containerStyle}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px' }}>
                <h2 style={{ margin: 0, fontSize: '22px', color: '#FFB6C1', fontWeight: 'bold' }}>AI AGENT LEARNING STATUS</h2>
                <button
                    onClick={handleTrain}
                    disabled={training}
                    style={trainButtonStyle}
                >
                    {training ? 'TRAINING...' : 'TRAIN NOW'}
                </button>
            </div>

            {stats && (
                <div style={statsGridStyle}>
                    <div style={statCardStyle}>
                        <div style={statLabelStyle}>Training Samples</div>
                        <div style={statValueStyle}>{stats.trainingSamples || 0}</div>
                        <div style={statDescStyle}>Feedback samples processed</div>
                    </div>

                    <div style={statCardStyle}>
                        <div style={statLabelStyle}>Unique Users</div>
                        <div style={statValueStyle}>{stats.uniqueUsers || 0}</div>
                        <div style={statDescStyle}>Users providing feedback</div>
                    </div>

                    <div style={statCardStyle}>
                        <div style={statLabelStyle}>Vocabulary Size</div>
                        <div style={statValueStyle}>{stats.vocabularySize || 0}</div>
                        <div style={statDescStyle}>AI model vocabulary</div>
                    </div>
                </div>
            )}

            <div style={{ marginTop: '20px', padding: '20px', background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)', borderRadius: '20px', border: '2px solid #FFB6C1', boxShadow: '0 4px 12px rgba(255, 182, 193, 0.2)' }}>
                <div style={{ fontSize: '14px', color: '#FFB6C1', marginBottom: '12px', fontWeight: 'bold' }}>LEARNING MECHANISM</div>
                <div style={{ fontSize: '13px', color: '#8B6F7E', lineHeight: '1.7', fontWeight: '500' }}>
                    The AI agent learns from user feedback in real-time. Each time a user rates a recommendation,
                    the agent processes the feedback and updates its knowledge base. Click "TRAIN NOW" to perform
                    batch training on all collected feedback data.
                </div>
            </div>
        </div>
    );
};

const containerStyle: React.CSSProperties = {
    maxWidth: '900px',
    margin: '0 auto',
    padding: '20px'
};

const statsGridStyle: React.CSSProperties = {
    display: 'grid',
    gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))',
    gap: '15px',
    marginBottom: '20px'
};

const statCardStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
    border: '2px solid #FFB6C1',
    borderRadius: '20px',
    padding: '25px',
    textAlign: 'center',
    boxShadow: '0 4px 12px rgba(255, 182, 193, 0.2)'
};

const statLabelStyle: React.CSSProperties = {
    fontSize: '12px',
    color: '#FFB6C1',
    textTransform: 'uppercase',
    letterSpacing: '1px',
    marginBottom: '10px',
    fontWeight: 'bold'
};

const statValueStyle: React.CSSProperties = {
    fontSize: '36px',
    color: '#FFB6C1',
    fontWeight: 'bold',
    marginBottom: '5px',
    textShadow: '2px 2px 4px rgba(255, 182, 193, 0.3)'
};

const statDescStyle: React.CSSProperties = {
    fontSize: '11px',
    color: '#8B6F7E',
    marginTop: '5px',
    fontWeight: '500'
};

const trainButtonStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    border: 'none',
    color: '#fff',
    padding: '12px 28px',
    borderRadius: '25px',
    cursor: 'pointer',
    fontSize: '13px',
    fontWeight: 'bold',
    transition: 'all 0.3s ease',
    boxShadow: '0 4px 15px rgba(255, 105, 180, 0.4)'
};
