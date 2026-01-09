import React, { useState } from 'react';

export const ProductGallery = ({ products, loading, onSelectProduct }: { products: any[], loading: boolean, onSelectProduct?: (product: any) => void }) => {
    const [filter, setFilter] = useState('');
    const [brandFilter, setBrandFilter] = useState('All');

    // Safety checks - ensure products is always an array
    const safeProducts = Array.isArray(products) ? products : [];
    
    // Debug logging
    React.useEffect(() => {
        console.log('ProductGallery render - loading:', loading, 'products count:', safeProducts.length);
        if (safeProducts.length > 0) {
            console.log('First product sample:', safeProducts[0]);
            console.log('Product keys:', Object.keys(safeProducts[0] || {}));
        }
    }, [loading, safeProducts.length]);

    if (loading) {
        return (
            <div style={{ color: '#888', padding: '20px', background: '#0a0a0a', minHeight: '200px' }}>
                Initializing neural catalog...
            </div>
        );
    }

    // Safe filtering with null checks - handle both camelCase and PascalCase
    const filtered = safeProducts.filter(p => {
        if (!p || typeof p !== 'object') return false;
        try {
            // Handle both camelCase (from JS) and PascalCase (from C# backend)
            const brand = p.brand || p.Brand || '';
            const name = p.name || p.Name || '';
            const category = p.category || p.Category || '';
            
            const matchesBrand = brandFilter === 'All' || (brand && String(brand) === String(brandFilter));
            const matchesFilter = !filter || 
                (name && String(name).toLowerCase().includes(filter.toLowerCase())) || 
                (category && String(category).toLowerCase().includes(filter.toLowerCase()));
            return matchesBrand && matchesFilter;
        } catch (err) {
            console.error('Error filtering product:', err, p);
            return false;
        }
    });

    if (filtered.length === 0) {
        return (
            <div style={{ padding: '40px', textAlign: 'center', color: '#888', background: '#0a0a0a', minHeight: '200px' }}>
                <div style={{ fontSize: '14px', marginBottom: '10px', color: '#aaa' }}>No products found</div>
                <div style={{ fontSize: '12px', color: '#666' }}>
                    {safeProducts.length === 0 
                        ? 'The catalog is empty. Add products using the + ADD PRODUCT button.'
                        : 'Try adjusting your filters.'}
                </div>
            </div>
        );
    }

    // Get unique brands safely - handle both camelCase and PascalCase
    const uniqueBrands = Array.from(
        new Set(
            safeProducts
                .map((p: any) => p?.brand || p?.Brand)
                .filter((b: any) => b && typeof b === 'string')
        )
    ) as string[];

    return (
        <div style={{ animation: 'fadeIn 0.5s ease', minHeight: '400px', color: '#fff', background: '#0a0a0a' }}>
            <div style={{ marginBottom: '20px', display: 'flex', gap: '15px', flexWrap: 'wrap' }}>
                <input
                    type="text"
                    placeholder="Filter by name or category..."
                    value={filter}
                    onChange={(e) => setFilter(e.target.value)}
                    style={inputStyle}
                />
                <select value={brandFilter} onChange={(e) => setBrandFilter(e.target.value)} style={inputStyle}>
                    <option value="All">All Brands</option>
                    {uniqueBrands.map((brand: string) => (
                        <option key={brand} value={brand}>{brand}</option>
                    ))}
                </select>
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(200px, 1fr))', gap: '20px' }}>
                {filtered.filter((p: any) => p && (p.id || p.Id)).map((product: any) => {
                    // Handle both camelCase and PascalCase property names
                    const productId = product.id || product.Id;
                    const productName = product.name || product.Name || 'Unnamed Product';
                    const productBrand = product.brand || product.Brand || 'Unknown';
                    const productCategory = product.category || product.Category || 'Uncategorized';
                    const productImageUrl = product.imageUrl || product.ImageUrl;
                    const productColors = product.colors || product.Colors || [];
                    
                    return (
                    <div 
                        key={productId} 
                        style={productCardStyle} 
                        className="product-card"
                        onMouseEnter={(e) => {
                            e.currentTarget.style.transform = 'translateY(-4px)';
                            e.currentTarget.style.boxShadow = '0 8px 16px rgba(0, 255, 204, 0.1)';
                            e.currentTarget.style.borderColor = '#333';
                        }}
                        onMouseLeave={(e) => {
                            e.currentTarget.style.transform = 'none';
                            e.currentTarget.style.boxShadow = 'none';
                            e.currentTarget.style.borderColor = '#222';
                        }}
                    >
                        <div style={{ height: '220px', background: '#1a1a1a', borderRadius: '8px', marginBottom: '10px', display: 'flex', alignItems: 'center', justifyContent: 'center', overflow: 'hidden' }}>
                            {productImageUrl && typeof productImageUrl === 'string' ? (
                                <img 
                                    src={productImageUrl.startsWith('http://') || productImageUrl.startsWith('https://') 
                                        ? productImageUrl 
                                        : `http://localhost:5019${productImageUrl}`} 
                                    alt={productName} 
                                    style={{ width: '100%', height: '100%', objectFit: 'cover' }}
                                    onError={(e) => {
                                        // Fallback if image fails to load
                                        const img = e.target as HTMLImageElement;
                                        img.style.display = 'none';
                                        const parent = img.parentElement;
                                        if (parent) {
                                            const placeholder = document.createElement('div');
                                            placeholder.style.cssText = 'font-size: 10px; color: #444; padding: 20px;';
                                            placeholder.textContent = '[ IMAGE UNAVAILABLE ]';
                                            parent.appendChild(placeholder);
                                        }
                                    }}
                                />
                            ) : (
                                <div style={{ fontSize: '10px', color: '#444' }}>[ NEURAL ASSET PREVIEW ]</div>
                            )}
                        </div>
                        <div style={{ fontSize: '12px', fontWeight: 'bold', color: '#fff', marginBottom: '4px' }}>
                            {productName}
                        </div>
                        <div style={{ fontSize: '10px', color: '#00ffcc', marginBottom: '8px' }}>
                            {productBrand} • {productCategory}
                        </div>
                        <div style={{ marginTop: '5px', display: 'flex', gap: '4px', flexWrap: 'wrap' }}>
                            {productColors && Array.isArray(productColors) && productColors.length > 0 
                                ? productColors.map((color: string, index: number) => (
                                    <span key={index} style={tagStyle(typeof color === 'string' ? color : String(color))}>
                                        {typeof color === 'string' ? color : String(color)}
                                    </span>
                                ))
                                : null}
                        </div>
                        <button
                            onClick={() => onSelectProduct?.({...product, id: productId})}
                            style={actionButtonStyle}
                            onMouseEnter={(e) => {
                                e.currentTarget.style.borderColor = '#00ffcc';
                                e.currentTarget.style.color = '#00ffcc';
                            }}
                            onMouseLeave={(e) => {
                                e.currentTarget.style.borderColor = '#333';
                                e.currentTarget.style.color = '#888';
                            }}
                        >
                            STYLE THIS
                        </button>
                    </div>
                    );
                })}
            </div>
        </div>
    );
};

const actionButtonStyle: React.CSSProperties = {
    marginTop: '15px',
    width: '100%',
    background: 'transparent',
    border: '1px solid #333',
    color: '#888',
    padding: '8px',
    borderRadius: '4px',
    fontSize: '10px',
    fontWeight: 'bold',
    cursor: 'pointer',
    transition: 'all 0.2s ease',
};

const inputStyle: React.CSSProperties = {
    background: '#1a1a1a',
    border: '1px solid #333',
    color: 'white',
    padding: '10px 15px',
    borderRadius: '4px',
    outline: 'none'
};

const productCardStyle: React.CSSProperties = {
    background: '#111',
    border: '1px solid #222',
    padding: '15px',
    borderRadius: '12px',
    transition: 'transform 0.2s ease, box-shadow 0.2s ease, border-color 0.2s ease',
    cursor: 'pointer',
    color: '#fff'
};

const tagStyle = (color: string) => ({
    fontSize: '8px',
    padding: '2px 6px',
    borderRadius: '10px',
    background: '#222',
    color: '#888',
    border: '1px solid #333'
});
