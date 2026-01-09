import React, { useState, useEffect } from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

export const AiLearningStatus: React.FC = () => {
    const [stats, setStats] = useState<any>(null);
    const [loading, setLoading] = useState(true);
    const [training, setTraining] = useState(false);

    useEffect(() => {
        fetchStats();
        const interval = setInterval(fetchStats, 5000); // Refresh every 5 seconds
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
            <div style={{ padding: '20px', color: '#888' }}>
                Loading AI learning status...
            </div>
        );
    }

    return (
        <div style={containerStyle}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px' }}>
                <h2 style={{ margin: 0, fontSize: '18px', color: '#00ffcc' }}>AI AGENT LEARNING STATUS</h2>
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
                        <div style={statLabelStyle}>Knowledge Base</div>
                        <div style={statValueStyle}>{stats.knowledgeBaseSize || 0}</div>
                        <div style={statDescStyle}>Stored patterns</div>
                    </div>

                    <div style={statCardStyle}>
                        <div style={statLabelStyle}>Vocabulary Size</div>
                        <div style={statValueStyle}>{stats.vocabularySize || 0}</div>
                        <div style={statDescStyle}>AI model vocabulary</div>
                    </div>
                </div>
            )}

            <div style={{ marginTop: '20px', padding: '15px', background: '#1a1a1a', borderRadius: '8px', border: '1px solid #333' }}>
                <div style={{ fontSize: '12px', color: '#888', marginBottom: '10px' }}>LEARNING MECHANISM</div>
                <div style={{ fontSize: '11px', color: '#aaa', lineHeight: '1.6' }}>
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
    background: '#1a1a1a',
    border: '1px solid #333',
    borderRadius: '8px',
    padding: '20px',
    textAlign: 'center'
};

const statLabelStyle: React.CSSProperties = {
    fontSize: '11px',
    color: '#888',
    textTransform: 'uppercase',
    letterSpacing: '1px',
    marginBottom: '10px'
};

const statValueStyle: React.CSSProperties = {
    fontSize: '32px',
    color: '#00ffcc',
    fontWeight: 'bold',
    marginBottom: '5px'
};

const statDescStyle: React.CSSProperties = {
    fontSize: '10px',
    color: '#666',
    marginTop: '5px'
};

const trainButtonStyle: React.CSSProperties = {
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

