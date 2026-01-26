import React, { useState, useEffect } from 'react';
import axios from 'axios';
import { ProductGallery } from './components/ProductGallery';
import { StyleRecommendations } from './components/StyleRecommendations';
import { ProductUploadForm } from './components/ProductUploadForm';
import { AiLearningStatus } from './components/AiLearningStatus';
import { Auth } from './components/Auth';
import { MyOutfitsView } from './components/MyOutfitsView';
import { AIStylistChat } from './components/AIStylistChat';
import { RecommendationFeed } from './components/RecommendationFeed';

const API_BASE = 'http://localhost:5019/api';

function App() {
    const [activeTab, setActiveTab] = useState('products');
    const [products, setProducts] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);
    const [selectedProductId, setSelectedProductId] = useState<string | null>(null);
    const [showUploadForm, setShowUploadForm] = useState(false);
    const [showAuth, setShowAuth] = useState(false);
    const [showAIStylist, setShowAIStylist] = useState(false);
    const [user, setUser] = useState<any>(null);
    const [outfitsRefreshKey, setOutfitsRefreshKey] = useState(0);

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
            setProducts([]);
            if (err.response) {
                console.error('Response status:', err.response.status);
                console.error('Response data:', err.response.data);
            }
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        const token = localStorage.getItem('token');
        const userId = localStorage.getItem('userId');
        if (token && userId) {
            setUser({ userId, token });
        }
        setLoading(false);
    }, []);

    useEffect(() => {
        if (user && activeTab === 'products') {
            fetchProducts();
        } else if (!user) {
            setProducts([]);
            setLoading(false);
        }
    }, [user, activeTab]);

    const handleStyleThis = (product: any) => {
        setSelectedProductId(product.id);
    };

    return (
        <div className="app-container" style={{ display: 'flex', flexDirection: 'column', height: '100vh', background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 50%, #FFC0CB 100%)', color: '#8B6F7E' }}>
            <header style={{ padding: '20px', borderBottom: '2px solid #FFB6C1', display: 'flex', justifyContent: 'space-between', alignItems: 'center', background: 'linear-gradient(135deg, #FFC0CB 0%, #FFB6C1 100%)', boxShadow: '0 2px 10px rgba(255, 182, 193, 0.2)' }}>
                <h1 style={{ margin: 0, fontSize: '28px', letterSpacing: '3px', fontWeight: 'bold', color: '#FFB6C1', textShadow: '2px 2px 4px rgba(255, 182, 193, 0.3)' }}>GFITS</h1>
                <div style={{ display: 'flex', alignItems: 'center', gap: '15px' }}>
                    <nav>
                        <button onClick={() => setActiveTab('products')} style={tabStyle(activeTab === 'products')}>CATALOG</button>
                        {user && <button onClick={() => setActiveTab('outfits')} style={tabStyle(activeTab === 'outfits')}>MY OUTFITS</button>}
                        <button onClick={() => setActiveTab('agent')} style={tabStyle(activeTab === 'agent')}>AGENT FEED</button>
                        <button onClick={() => setActiveTab('learning')} style={tabStyle(activeTab === 'learning')}>AI LEARNING</button>
                        {user && <button onClick={() => setShowAIStylist(true)} style={tabStyle(false)}>AI STYLIST</button>}
                    </nav>
                    {user ? (
                        <div style={{ display: 'flex', alignItems: 'center', gap: '10px' }}>
                            <span style={{ fontSize: '12px', color: '#FFB6C1', fontWeight: '500' }}>{user.name || user.email}</span>
                            <button
                                onClick={() => {
                                    localStorage.removeItem('token');
                                    localStorage.removeItem('userId');
                                    setUser(null);
                                }}
                                style={{
                                    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
                                    border: '2px solid #FFB6C1',
                                    color: '#8B6F7E',
                                    padding: '8px 16px',
                                    borderRadius: '20px',
                                    cursor: 'pointer',
                                    fontSize: '11px',
                                    fontWeight: 'bold',
                                    boxShadow: '0 2px 8px rgba(255, 105, 180, 0.3)',
                                    transition: 'all 0.3s ease'
                                }}
                                onMouseEnter={(e) => {
                                    e.currentTarget.style.transform = 'scale(1.05)';
                                    e.currentTarget.style.boxShadow = '0 4px 12px rgba(255, 105, 180, 0.5)';
                                }}
                                onMouseLeave={(e) => {
                                    e.currentTarget.style.transform = 'scale(1)';
                                    e.currentTarget.style.boxShadow = '0 2px 8px rgba(255, 105, 180, 0.3)';
                                }}
                            >
                                SIGN OUT
                            </button>
                        </div>
                    ) : (
                        <button
                            onClick={() => setShowAuth(true)}
                            style={{
                                background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
                                border: 'none',
                                color: '#8B6F7E',
                                padding: '10px 20px',
                                borderRadius: '25px',
                                cursor: 'pointer',
                                fontSize: '12px',
                                fontWeight: 'bold',
                                boxShadow: '0 4px 15px rgba(255, 182, 193, 0.3)',
                                transition: 'all 0.3s ease'
                            }}
                            onMouseEnter={(e) => {
                                e.currentTarget.style.transform = 'scale(1.1)';
                                e.currentTarget.style.boxShadow = '0 6px 20px rgba(255, 182, 193, 0.5)';
                            }}
                            onMouseLeave={(e) => {
                                e.currentTarget.style.transform = 'scale(1)';
                                e.currentTarget.style.boxShadow = '0 4px 15px rgba(255, 182, 193, 0.3)';
                            }}
                        >
                            SIGN IN
                        </button>
                    )}
                </div>
            </header>

            <main style={{ flex: 1, overflowY: 'auto', padding: '20px', background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)' }}>
                {activeTab === 'learning' && <AiLearningStatus />}
                {activeTab === 'agent' && <RecommendationFeed />}
                {activeTab === 'products' && (
                    <div style={{ background: 'transparent', minHeight: '100%' }}>
                        {!user ? (
                            <div style={{ textAlign: 'center', padding: '60px 20px', color: '#FFB6C1' }}>
                                <div style={{ fontSize: '20px', marginBottom: '10px', color: '#FFB6C1', fontWeight: 'bold' }}>CATALOG ACCESS REQUIRED</div>
                                <div style={{ fontSize: '14px', marginBottom: '30px', color: '#8B6F7E' }}>Please sign in to access the product catalog</div>
                                <button
                                    onClick={() => setShowAuth(true)}
                                    style={{
                                        background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
                                        border: 'none',
                                        color: '#8B6F7E',
                                        padding: '15px 30px',
                                        borderRadius: '30px',
                                        cursor: 'pointer',
                                        fontSize: '14px',
                                        fontWeight: 'bold',
                                        boxShadow: '0 4px 15px rgba(255, 182, 193, 0.3)',
                                        transition: 'all 0.3s ease'
                                    }}
                                    onMouseEnter={(e) => {
                                        e.currentTarget.style.transform = 'scale(1.1)';
                                        e.currentTarget.style.boxShadow = '0 6px 20px rgba(255, 182, 193, 0.5)';
                                    }}
                                    onMouseLeave={(e) => {
                                        e.currentTarget.style.transform = 'scale(1)';
                                        e.currentTarget.style.boxShadow = '0 4px 15px rgba(255, 182, 193, 0.3)';
                                    }}
                                >
                                    SIGN IN
                                </button>
                            </div>
                        ) : (
                            <>
                                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px' }}>
                                    <h2 style={{ margin: 0, fontSize: '20px', color: '#FFB6C1', fontWeight: 'bold' }}>PRODUCT CATALOG</h2>
                                    <button
                                        onClick={() => setShowUploadForm(true)}
                                        style={{
                                            background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
                                            border: 'none',
                                            color: '#8B6F7E',
                                            padding: '12px 24px',
                                            borderRadius: '25px',
                                            cursor: 'pointer',
                                            fontSize: '13px',
                                            fontWeight: 'bold',
                                            boxShadow: '0 4px 15px rgba(255, 182, 193, 0.3)',
                                            transition: 'all 0.3s ease'
                                        }}
                                        onMouseEnter={(e) => {
                                            e.currentTarget.style.transform = 'scale(1.05)';
                                            e.currentTarget.style.boxShadow = '0 6px 20px rgba(255, 182, 193, 0.5)';
                                        }}
                                        onMouseLeave={(e) => {
                                            e.currentTarget.style.transform = 'scale(1)';
                                            e.currentTarget.style.boxShadow = '0 4px 15px rgba(255, 182, 193, 0.3)';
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

            {showAIStylist && (
                <AIStylistChat
                    onClose={() => setShowAIStylist(false)}
                />
            )}
        </div>
    );
}

const tabStyle = (active: boolean) => ({
    background: active ? 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)' : 'transparent',
    border: 'none',
    color: active ? '#8B6F7E' : '#6B4F5E',
    cursor: 'pointer',
    padding: '12px 24px',
    fontSize: '14px',
    fontWeight: 'bold',
    borderRadius: active ? '20px 20px 0 0' : '0',
    borderBottom: active ? '3px solid #FFB6C1' : 'none',
    transition: 'all 0.3s ease',
    boxShadow: active ? '0 2px 8px rgba(255, 182, 193, 0.2)' : 'none'
});

export default App;
