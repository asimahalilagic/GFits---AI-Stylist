import React, { useState, useEffect } from 'react';
import axios from 'axios';
import { ProductGallery } from './components/ProductGallery';
import { RecommendationFeed } from './components/RecommendationFeed';
import { StyleRecommendations } from './components/StyleRecommendations';
import { ProductUploadForm } from './components/ProductUploadForm';
import { AiLearningStatus } from './components/AiLearningStatus';
import { Auth } from './components/Auth';
import { MyOutfitsView } from './components/MyOutfitsView';

const API_BASE = 'http://localhost:5019/api';

function App() {
    const [activeTab, setActiveTab] = useState('agent');
    const [products, setProducts] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);
    const [selectedProductId, setSelectedProductId] = useState<string | null>(null);
    const [showUploadForm, setShowUploadForm] = useState(false);
    const [showAuth, setShowAuth] = useState(false);
    const [user, setUser] = useState<any>(null);
    const [outfitsRefreshKey, setOutfitsRefreshKey] = useState(0); // For refreshing My Outfits

        const fetchProducts = async () => {
        if (!user) {
            setProducts([]);
            setLoading(false);
            return;
        }
        try {
            setLoading(true);
            const token = localStorage.getItem('token');
            const res = await axios.get(`${API_BASE}/products`, {
                headers: { Authorization: `Bearer ${token}` }
            });
            console.log('Products fetched:', res.data?.length || 0, 'items');
            console.log('First product sample:', res.data?.[0]);
            setProducts(Array.isArray(res.data) ? res.data : []);
        } catch (err: any) {
            console.error('Failed to fetch products', err);
            setProducts([]); // Set empty array on error
            if (err.response) {
                console.error('Response status:', err.response.status);
                console.error('Response data:', err.response.data);
            }
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        // Check if user is already signed in
        const token = localStorage.getItem('token');
        const userId = localStorage.getItem('userId');
        if (token && userId) {
            setUser({ userId, token });
        }
    }, []);

    useEffect(() => {
        if (user && activeTab === 'products') {
            fetchProducts();
        } else if (!user) {
            setProducts([]);
        }
    }, [user, activeTab]);

    const handleStyleThis = (product: any) => {
        setSelectedProductId(product.id);
    };

    return (
        <div className="app-container" style={{ display: 'flex', flexDirection: 'column', height: '100vh', background: '#0a0a0a', color: '#fff' }}>
            <header style={{ padding: '20px', borderBottom: '1px solid #333', display: 'flex', justifyContent: 'space-between', alignItems: 'center', background: '#111' }}>
                <h1 style={{ margin: 0, fontSize: '24px', letterSpacing: '2px' }}>GFITS <span style={{ color: '#00ffcc', fontSize: '12px' }}>AUTONOMOUS AGENT</span></h1>
                <div style={{ display: 'flex', alignItems: 'center', gap: '15px' }}>
                    <nav>
                        <button onClick={() => setActiveTab('agent')} style={tabStyle(activeTab === 'agent')}>AGENT FEED</button>
                        <button onClick={() => setActiveTab('products')} style={tabStyle(activeTab === 'products')}>CATALOG</button>
                        {user && <button onClick={() => setActiveTab('outfits')} style={tabStyle(activeTab === 'outfits')}>MY OUTFITS</button>}
                        <button onClick={() => setActiveTab('learning')} style={tabStyle(activeTab === 'learning')}>AI LEARNING</button>
                    </nav>
                    {user ? (
                        <div style={{ display: 'flex', alignItems: 'center', gap: '10px' }}>
                            <span style={{ fontSize: '11px', color: '#888' }}>{user.name || user.email}</span>
                            <button 
                                onClick={() => {
                                    localStorage.removeItem('token');
                                    localStorage.removeItem('userId');
                                    setUser(null);
                                }}
                                style={{
                                    background: 'transparent',
                                    border: '1px solid #333',
                                    color: '#888',
                                    padding: '6px 12px',
                                    borderRadius: '4px',
                                    cursor: 'pointer',
                                    fontSize: '11px'
                                }}
                            >
                                SIGN OUT
                            </button>
                        </div>
                    ) : (
                        <button 
                            onClick={() => setShowAuth(true)}
                            style={{
                                background: '#00ffcc',
                                border: 'none',
                                color: '#000',
                                padding: '8px 16px',
                                borderRadius: '4px',
                                cursor: 'pointer',
                                fontSize: '11px',
                                fontWeight: 'bold'
                            }}
                        >
                            SIGN IN
                        </button>
                    )}
                </div>
            </header>

            <main style={{ flex: 1, overflowY: 'auto', padding: '20px', background: '#0a0a0a' }}>
                {activeTab === 'agent' && <RecommendationFeed />}
                {activeTab === 'learning' && <AiLearningStatus />}
                {activeTab === 'products' && (
                    <div style={{ background: '#0a0a0a', minHeight: '100%' }}>
                        {!user ? (
                            <div style={{ textAlign: 'center', padding: '60px 20px', color: '#888' }}>
                                <div style={{ fontSize: '16px', marginBottom: '10px', color: '#666' }}>CATALOG ACCESS REQUIRED</div>
                                <div style={{ fontSize: '12px', marginBottom: '20px' }}>Please sign in to access the product catalog</div>
                                <button 
                                    onClick={() => setShowAuth(true)}
                                    style={{
                                        background: '#00ffcc',
                                        border: 'none',
                                        color: '#000',
                                        padding: '12px 24px',
                                        borderRadius: '6px',
                                        cursor: 'pointer',
                                        fontSize: '12px',
                                        fontWeight: 'bold'
                                    }}
                                >
                                    SIGN IN
                                </button>
                            </div>
                        ) : (
                            <>
                                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px' }}>
                                    <h2 style={{ margin: 0, fontSize: '16px', color: '#888' }}>PRODUCT CATALOG</h2>
                                    <button 
                                        onClick={() => setShowUploadForm(true)}
                                        style={{
                                            background: '#00ffcc',
                                            border: 'none',
                                            color: '#000',
                                            padding: '10px 20px',
                                            borderRadius: '4px',
                                            cursor: 'pointer',
                                            fontSize: '12px',
                                            fontWeight: 'bold',
                                            transition: 'all 0.2s ease'
                                        }}
                                    >
                                        + ADD PRODUCT
                                    </button>
                                </div>
                                <ProductGallery products={products} loading={loading} onSelectProduct={handleStyleThis} />
                            </>
                        )}
                    </div>
                )}
                {activeTab === 'outfits' && user && (
                    <MyOutfitsView 
                        userId={user.userId} 
                        token={user.token}
                        refreshTrigger={outfitsRefreshKey}
                    />
                )}
            </main>

            {selectedProductId && (
                <StyleRecommendations 
                    productId={selectedProductId} 
                    onClose={() => setSelectedProductId(null)}
                    onAccept={(outfit) => {
                        console.log('Outfit accepted:', outfit);
                        // Force refresh of My Outfits
                        setOutfitsRefreshKey(prev => prev + 1);
                        if (activeTab !== 'outfits') {
                            setActiveTab('outfits');
                        }
                        setSelectedProductId(null);
                    }}
                />
            )}

            {showAuth && (
                <Auth 
                    onAuthSuccess={(token, userData) => {
                        setUser({ ...userData, token });
                        setShowAuth(false);
                    }}
                    onClose={() => setShowAuth(false)}
                />
            )}

            {showUploadForm && (
                <ProductUploadForm 
                    onProductAdded={fetchProducts}
                    onClose={() => setShowUploadForm(false)} 
                />
            )}
        </div>
    );
}

const tabStyle = (active: boolean) => ({
    background: 'none',
    border: 'none',
    color: active ? '#00ffcc' : '#888',
    cursor: 'pointer',
    padding: '10px 20px',
    fontSize: '14px',
    fontWeight: 'bold',
    borderBottom: active ? '2px solid #00ffcc' : 'none',
    transition: 'all 0.3s ease'
});

export default App;
