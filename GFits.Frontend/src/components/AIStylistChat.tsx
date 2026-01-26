import React, { useState, useRef, useEffect } from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

interface Message {
    id: string;
    text: string;
    isUser: boolean;
    timestamp: Date;
    outfits?: OutfitRecommendation[];
    suggestions?: string[];
}

interface OutfitRecommendation {
    products: Product[];
    score: number;
    explanation: string;
}

interface Product {
    id: string;
    name: string;
    brand: string;
    category: string;
    imageUrl?: string;
    colors: string[];
    styleTags: string[];
    trendTags: string[];
}

interface AIStylistChatProps {
    onClose: () => void;
}

export const AIStylistChat: React.FC<AIStylistChatProps> = ({ onClose }) => {
    const [messages, setMessages] = useState<Message[]>([
        {
            id: '1',
            text: "Hi! I'm your AI Stylist. Tell me what kind of outfit you're looking for! For example: 'Give me an all white outfit that is elegant' or 'I need a casual outfit for a coffee date'.",
            isUser: false,
            timestamp: new Date()
        }
    ]);
    const [inputText, setInputText] = useState('');
    const [loading, setLoading] = useState(false);
    const messagesEndRef = useRef<HTMLDivElement>(null);

    useEffect(() => {
        scrollToBottom();
    }, [messages]);

    const scrollToBottom = () => {
        messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
    };

    const handleSend = async () => {
        if (!inputText.trim() || loading) return;

        const userMessage: Message = {
            id: Date.now().toString(),
            text: inputText,
            isUser: true,
            timestamp: new Date()
        };

        setMessages(prev => [...prev, userMessage]);
        setInputText('');
        setLoading(true);

        try {
            const token = localStorage.getItem('token');
            if (!token) {
                setMessages(prev => [...prev, {
                    id: (Date.now() + 1).toString(),
                    text: 'You must be logged in to use the AI Stylist. Please sign in first.',
                    isUser: false,
                    timestamp: new Date()
                }]);
                setLoading(false);
                return;
            }

            const response = await axios.post(
                `${API_BASE}/stylist/chat`,
                { message: inputText },
                {
                    headers: {
                        'Authorization': `Bearer ${token}`
                    }
                }
            );

            const aiMessage: Message = {
                id: (Date.now() + 1).toString(),
                text: response.data.message,
                isUser: false,
                timestamp: new Date(),
                outfits: response.data.outfits || [],
                suggestions: response.data.suggestions || []
            };

            setMessages(prev => [...prev, aiMessage]);
        } catch (err: any) {
            console.error('Error sending message:', err);
            setMessages(prev => [...prev, {
                id: (Date.now() + 1).toString(),
                text: err.response?.data?.message || 'Sorry, I encountered an error. Please try again.',
                isUser: false,
                timestamp: new Date()
            }]);
        } finally {
            setLoading(false);
        }
    };

    const handleKeyPress = (e: React.KeyboardEvent) => {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            handleSend();
        }
    };

    return (
        <div style={overlayStyle} onClick={onClose}>
            <div style={chatContainerStyle} onClick={(e) => e.stopPropagation()}>
                <div style={headerStyle}>
                    <h2 style={{ margin: 0, fontSize: '22px', color: '#FFB6C1', fontWeight: 'bold' }}>AI STYLIST</h2>
                    <button onClick={onClose} style={closeButtonStyle}>✕</button>
                </div>

                <div style={messagesContainerStyle}>
                    {messages.map((message) => (
                        <div key={message.id} style={message.isUser ? userMessageStyle : aiMessageStyle}>
                            <div style={messageBubbleStyle(message.isUser)}>
                                <div style={messageTextStyle}>{message.text}</div>

                                {message.outfits && message.outfits.length > 0 && (
                                    <div style={outfitsContainerStyle}>
                                        {message.outfits.map((outfit, idx) => (
                                            <div key={idx} style={outfitCardStyle}>
                                                <div style={outfitHeaderStyle}>
                                                    <span style={{ fontSize: '12px', color: '#FFB6C1', fontWeight: 'bold' }}>
                                                        {outfit.explanation}
                                                    </span>
                                                    <span style={{ fontSize: '11px', color: '#FFB6C1', fontWeight: '500' }}>
                                                        Score: {(outfit.score * 100).toFixed(0)}%
                                                    </span>
                                                </div>
                                                <div style={productsGridStyle}>
                                                    {outfit.products.map((product) => (
                                                        <div key={product.id} style={productCardStyle}>
                                                            <img
                                                                src={product.imageUrl?.startsWith('http')
                                                                    ? product.imageUrl
                                                                    : `http://localhost:5019${product.imageUrl || '/images/placeholder.jpg'}`}
                                                                alt={product.name}
                                                                style={productImageStyle}
                                                                onError={(e) => {
                                                                    (e.target as HTMLImageElement).src = 'http://localhost:5019/images/placeholder.jpg';
                                                                }}
                                                            />
                                                            <div style={productInfoStyle}>
                                                                <div style={{ fontSize: '11px', fontWeight: 'bold', color: '#FFB6C1' }}>
                                                                    {product.name}
                                                                </div>
                                                                <div style={{ fontSize: '10px', color: '#FFB6C1' }}>
                                                                    {product.brand} • {product.category}
                                                                </div>
                                                            </div>
                                                        </div>
                                                    ))}
                                                </div>
                                            </div>
                                        ))}
                                    </div>
                                )}

                                {message.suggestions && message.suggestions.length > 0 && (
                                    <div style={suggestionsStyle}>
                                        <div style={{ fontSize: '10px', color: '#888', marginBottom: '5px' }}>Suggestions:</div>
                                        {message.suggestions.map((suggestion, idx) => (
                                            <div key={idx} style={suggestionItemStyle}>• {suggestion}</div>
                                        ))}
                                    </div>
                                )}

                                <div style={timestampStyle}>
                                    {message.timestamp.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
                                </div>
                            </div>
                        </div>
                    ))}
                    {loading && (
                        <div style={aiMessageStyle}>
                            <div style={messageBubbleStyle(false)}>
                                <div style={messageTextStyle}>Thinking...</div>
                            </div>
                        </div>
                    )}
                    <div ref={messagesEndRef} />
                </div>

                <div style={inputContainerStyle}>
                    <input
                        type="text"
                        value={inputText}
                        onChange={(e) => setInputText(e.target.value)}
                        onKeyPress={handleKeyPress}
                        placeholder="Ask for an outfit... (e.g., 'all white elegant outfit')"
                        style={inputStyle}
                        disabled={loading}
                    />
                    <button
                        onClick={handleSend}
                        disabled={loading || !inputText.trim()}
                        style={sendButtonStyle}
                    >
                        SEND
                    </button>
                </div>
            </div>
        </div>
    );
};

const overlayStyle: React.CSSProperties = {
    position: 'fixed',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
    background: 'rgba(255, 182, 193, 0.7)',
    backdropFilter: 'blur(5px)',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    zIndex: 1000,
    padding: '20px'
};

const chatContainerStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
    border: '3px solid #FFB6C1',
    borderRadius: '25px',
    width: '100%',
    maxWidth: '800px',
    height: '90vh',
    maxHeight: '700px',
    display: 'flex',
    flexDirection: 'column',
    boxShadow: '0 15px 50px rgba(255, 105, 180, 0.4)'
};

const headerStyle: React.CSSProperties = {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    padding: '20px',
    borderBottom: '2px solid #FFB6C1',
    background: 'linear-gradient(135deg, #FFC0CB 0%, #FFB6C1 100%)',
    borderRadius: '25px 25px 0 0'
};

const closeButtonStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    border: '2px solid #FFB6C1',
    color: '#8B6F7E',
    padding: '8px 14px',
    borderRadius: '20px',
    cursor: 'pointer',
    fontSize: '16px',
    fontWeight: 'bold',
    boxShadow: '0 2px 8px rgba(255, 105, 180, 0.3)',
    transition: 'all 0.3s ease'
};

const messagesContainerStyle: React.CSSProperties = {
    flex: 1,
    overflowY: 'auto',
    padding: '20px',
    display: 'flex',
    flexDirection: 'column',
    gap: '15px'
};

const userMessageStyle: React.CSSProperties = {
    display: 'flex',
    justifyContent: 'flex-end'
};

const aiMessageStyle: React.CSSProperties = {
    display: 'flex',
    justifyContent: 'flex-start'
};

const messageBubbleStyle = (isUser: boolean): React.CSSProperties => ({
    maxWidth: '70%',
    padding: '14px 18px',
    borderRadius: '20px',
    background: isUser ? 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)' : 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)',
    color: isUser ? '#fff' : '#8B6F7E',
    border: isUser ? 'none' : '2px solid #FFB6C1',
    boxShadow: isUser ? '0 4px 12px rgba(255, 105, 180, 0.4)' : '0 2px 8px rgba(255, 182, 193, 0.2)'
});

const messageTextStyle: React.CSSProperties = {
    fontSize: '13px',
    lineHeight: '1.5',
    marginBottom: '8px'
};

const outfitsContainerStyle: React.CSSProperties = {
    marginTop: '10px',
    display: 'flex',
    flexDirection: 'column',
    gap: '10px'
};

const outfitCardStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
    border: '2px solid #FFB6C1',
    borderRadius: '15px',
    padding: '15px',
    boxShadow: '0 4px 12px rgba(255, 182, 193, 0.2)'
};

const outfitHeaderStyle: React.CSSProperties = {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: '10px'
};

const productsGridStyle: React.CSSProperties = {
    display: 'grid',
    gridTemplateColumns: 'repeat(auto-fill, minmax(100px, 1fr))',
    gap: '10px'
};

const productCardStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
    borderRadius: '12px',
    overflow: 'hidden',
    border: '2px solid #FFB6C1',
    boxShadow: '0 2px 8px rgba(255, 182, 193, 0.2)'
};

const productImageStyle: React.CSSProperties = {
    width: '100%',
    height: '120px',
    objectFit: 'cover',
    background: '#1a1a1a'
};

const productInfoStyle: React.CSSProperties = {
    padding: '8px',
    display: 'flex',
    flexDirection: 'column',
    gap: '4px'
};

const suggestionsStyle: React.CSSProperties = {
    marginTop: '10px',
    padding: '12px',
    background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)',
    borderRadius: '15px',
    border: '2px solid #FFB6C1'
};

const suggestionItemStyle: React.CSSProperties = {
    fontSize: '12px',
    color: '#8B6F7E',
    marginTop: '6px',
    fontWeight: '500'
};

const timestampStyle: React.CSSProperties = {
    fontSize: '9px',
    color: '#666',
    marginTop: '5px',
    textAlign: 'right'
};

const inputContainerStyle: React.CSSProperties = {
    display: 'flex',
    gap: '10px',
    padding: '20px',
    borderTop: '2px solid #FFB6C1',
    background: 'linear-gradient(135deg, #FFC0CB 0%, #FFB6C1 100%)',
    borderRadius: '0 0 25px 25px'
};

const inputStyle: React.CSSProperties = {
    flex: 1,
    background: '#fff',
    border: '2px solid #FFB6C1',
    color: '#8B6F7E',
    padding: '14px 18px',
    borderRadius: '25px',
    fontSize: '14px',
    outline: 'none',
    boxShadow: '0 2px 8px rgba(255, 182, 193, 0.2)'
};

const sendButtonStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    border: 'none',
    color: '#fff',
    padding: '14px 28px',
    borderRadius: '25px',
    cursor: 'pointer',
    fontSize: '13px',
    fontWeight: 'bold',
    transition: 'all 0.3s ease',
    boxShadow: '0 4px 15px rgba(255, 105, 180, 0.4)'
};
