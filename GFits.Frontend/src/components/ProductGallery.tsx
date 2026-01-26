import React, { useState } from 'react';

export const ProductGallery = ({ products, loading, onSelectProduct }: { products: any[], loading: boolean, onSelectProduct?: (product: any) => void }) => {
    const [filter, setFilter] = useState('');
    const [brandFilter, setBrandFilter] = useState('All');

    const safeProducts = Array.isArray(products) ? products : [];

    React.useEffect(() => {
        console.log('ProductGallery render - loading:', loading, 'products count:', safeProducts.length);
        if (safeProducts.length > 0) {
            console.log('First product sample:', safeProducts[0]);
            console.log('Product keys:', Object.keys(safeProducts[0] || {}));
        }
    }, [loading, safeProducts.length]);

    if (loading) {
        return (
            <div style={{ color: '#FFB6C1', padding: '20px', background: 'transparent', minHeight: '200px', textAlign: 'center', fontSize: '16px' }}>
                Initializing catalog...
            </div>
        );
    }

    const filtered = safeProducts.filter(p => {
        if (!p || typeof p !== 'object') return false;
        try {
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
            <div style={{ padding: '40px', textAlign: 'center', color: '#FFB6C1', background: 'transparent', minHeight: '200px' }}>
                <div style={{ fontSize: '18px', marginBottom: '10px', color: '#FFB6C1', fontWeight: 'bold' }}>No products found</div>
                <div style={{ fontSize: '14px', color: '#8B6F7E' }}>
                    {safeProducts.length === 0
                        ? 'The catalog is empty. Add products using the + ADD PRODUCT button.'
                        : 'Try adjusting your filters.'}
                </div>
            </div>
        );
    }

    const uniqueBrands = Array.from(
        new Set(
            safeProducts
                .map((p: any) => p?.brand || p?.Brand)
                .filter((b: any) => b && typeof b === 'string')
        )
    ) as string[];

    return (
        <div style={{ animation: 'fadeIn 0.5s ease', minHeight: '400px', color: '#8B6F7E', background: 'transparent' }}>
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
                            e.currentTarget.style.transform = 'translateY(-8px) scale(1.02)';
                            e.currentTarget.style.boxShadow = '0 12px 24px rgba(255, 182, 193, 0.3)';
                            e.currentTarget.style.borderColor = '#FFB6C1';
                        }}
                        onMouseLeave={(e) => {
                            e.currentTarget.style.transform = 'none';
                            e.currentTarget.style.boxShadow = '0 4px 12px rgba(255, 182, 193, 0.2)';
                            e.currentTarget.style.borderColor = '#FFB6C1';
                        }}
                    >
                        <div style={{ height: '220px', background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)', borderRadius: '12px', marginBottom: '10px', display: 'flex', alignItems: 'center', justifyContent: 'center', overflow: 'hidden', border: '2px solid #FFB6C1' }}>
                            {productImageUrl && typeof productImageUrl === 'string' ? (
                                <img
                                    src={productImageUrl.startsWith('http://') || productImageUrl.startsWith('https://')
                                        ? productImageUrl
                                        : `http://localhost:5019${productImageUrl}`}
                                    alt={productName}
                                    style={{ width: '100%', height: '100%', objectFit: 'cover' }}
                                    onError={(e) => {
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
                        <div style={{ fontSize: '13px', fontWeight: 'bold', color: '#FFB6C1', marginBottom: '4px' }}>
                            {productName}
                        </div>
                        <div style={{ fontSize: '11px', color: '#FFB6C1', marginBottom: '8px', fontWeight: '500' }}>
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
                                e.currentTarget.style.borderColor = '#FFB6C1';
                                e.currentTarget.style.color = '#FFB6C1';
                                e.currentTarget.style.background = 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)';
                                e.currentTarget.style.transform = 'scale(1.05)';
                            }}
                            onMouseLeave={(e) => {
                                e.currentTarget.style.borderColor = '#FFB6C1';
                                e.currentTarget.style.color = '#FFB6C1';
                                e.currentTarget.style.background = 'transparent';
                                e.currentTarget.style.transform = 'scale(1)';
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
    border: '2px solid #FFB6C1',
    color: '#FFB6C1',
    padding: '10px',
    borderRadius: '20px',
    fontSize: '11px',
    fontWeight: 'bold',
    cursor: 'pointer',
    transition: 'all 0.3s ease',
    boxShadow: '0 2px 8px rgba(255, 182, 193, 0.2)',
};

const inputStyle: React.CSSProperties = {
    background: '#fff',
    border: '2px solid #FFB6C1',
    color: '#8B6F7E',
    padding: '12px 18px',
    borderRadius: '25px',
    outline: 'none',
    fontSize: '13px',
    boxShadow: '0 2px 8px rgba(255, 182, 193, 0.2)',
    transition: 'all 0.3s ease'
};

const productCardStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
    border: '2px solid #FFB6C1',
    padding: '15px',
    borderRadius: '20px',
    transition: 'transform 0.3s ease, box-shadow 0.3s ease, border-color 0.3s ease',
    cursor: 'pointer',
    color: '#8B6F7E',
    boxShadow: '0 4px 12px rgba(255, 182, 193, 0.2)'
};

const tagStyle = (color: string) => ({
    fontSize: '9px',
    padding: '4px 10px',
    borderRadius: '15px',
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    color: '#8B6F7E',
    border: '1px solid #FFB6C1',
    fontWeight: '500'
});
