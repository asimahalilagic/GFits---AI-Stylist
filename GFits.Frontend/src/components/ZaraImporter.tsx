import React, { useState } from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

export const ZaraImporter = ({ onImported }: { onImported: (product: any) => void }) => {
    const [url, setUrl] = useState('');
    const [loading, setLoading] = useState(false);

    const handleImport = async () => {
        if (!url) return;
        setLoading(true);
        try {
            const res = await axios.post(`${API_BASE}/products/import`, { url });
            onImported(res.data);
            setUrl('');
            alert(`Successfully imported: ${res.data.name}`);
        } catch (err) {
            console.error(err);
            alert('Failed to import Zara product. Ensure the backend is running.');
        } finally {
            setLoading(false);
        }
    };

    return (
        <div style={containerStyle}>
            <div style={{ fontSize: '10px', color: '#888', marginBottom: '10px' }}>[ ZARA URL INTEGRATION ]</div>
            <div style={{ display: 'flex', gap: '10px' }}>
                <input
                    type="text"
                    placeholder="https://www.zara.com/..."
                    value={url}
                    onChange={(e) => setUrl(e.target.value)}
                    style={inputStyle}
                />
                <button
                    onClick={handleImport}
                    disabled={loading}
                    style={buttonStyle(loading)}
                >
                    {loading ? 'SCRAPING...' : 'IMPORT ITEM'}
                </button>
            </div>
        </div>
    );
};

const containerStyle: React.CSSProperties = {
    background: '#111',
    border: '1px solid #333',
    padding: '20px',
    borderRadius: '12px',
    marginBottom: '30px'
};

const inputStyle: React.CSSProperties = {
    flex: 1,
    background: '#000',
    border: '1px solid #444',
    color: 'white',
    padding: '12px',
    borderRadius: '6px'
};

const buttonStyle = (loading: boolean) => ({
    background: loading ? '#333' : '#00ffcc',
    color: '#000',
    border: 'none',
    padding: '0 20px',
    borderRadius: '6px',
    fontWeight: 'bold',
    cursor: loading ? 'not-allowed' : 'pointer'
});
