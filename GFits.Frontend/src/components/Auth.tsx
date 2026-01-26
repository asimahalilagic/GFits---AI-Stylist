import React, { useState } from 'react';
import axios from 'axios';

const API_BASE = 'http://localhost:5019/api';

interface AuthProps {
    onAuthSuccess: (token: string, user: any) => void;
    onClose: () => void;
}

export const Auth: React.FC<AuthProps> = ({ onAuthSuccess, onClose }) => {
    const [isSignUp, setIsSignUp] = useState(false);
    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');
    const [name, setName] = useState('');
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState<string | null>(null);

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setError(null);
        setLoading(true);

        try {
            const endpoint = isSignUp ? 'signup' : 'signin';
            console.log(`[FRONTEND AUTH] Attempting ${endpoint} for email: ${email}`);

            const response = await axios.post(`${API_BASE}/auth/${endpoint}`, {
                email: email.trim(),
                password,
                ...(isSignUp && name ? { name: name.trim() } : {})
            });

            console.log(`[FRONTEND AUTH] ${endpoint} response:`, response.data);

            const { token, userId, email: userEmail, name: userName } = response.data;

            if (!token || !userId) {
                throw new Error('Invalid response from server');
            }

            localStorage.setItem('token', token);
            localStorage.setItem('userId', userId);
            console.log(`[FRONTEND AUTH] Token and userId saved to localStorage`);

            onAuthSuccess(token, { userId, email: userEmail, name: userName });
            onClose();
        } catch (err: any) {
            console.error(`[FRONTEND AUTH] ${isSignUp ? 'Sign up' : 'Sign in'} error:`, err);
            console.error(`[FRONTEND AUTH] Error type:`, err.name);
            console.error(`[FRONTEND AUTH] Error message:`, err.message);
            console.error(`[FRONTEND AUTH] Response status:`, err.response?.status);
            console.error(`[FRONTEND AUTH] Response data:`, err.response?.data);
            console.error(`[FRONTEND AUTH] Request URL:`, `${API_BASE}/auth/${isSignUp ? 'signup' : 'signin'}`);

            let errorMessage = '';
            if (err.code === 'ERR_NETWORK' || err.message?.includes('Network Error') || err.message?.includes('Failed to fetch')) {
                errorMessage = 'Network error: Cannot connect to server. Please check if backend is running on http://localhost:5019';
            } else if (err.response?.status === 401) {
                errorMessage = 'Invalid email or password.';
            } else if (err.response?.status === 500) {
                errorMessage = err.response?.data?.message || 'Server error. Please try again.';
            } else if (err.response?.data?.message) {
                errorMessage = err.response.data.message;
            } else {
                errorMessage = err.message || `Failed to ${isSignUp ? 'sign up' : 'sign in'}`;
            }

            setError(errorMessage);
        } finally {
            setLoading(false);
        }
    };

    return (
        <div style={overlayStyle} onClick={onClose}>
            <div style={modalStyle} onClick={(e) => e.stopPropagation()}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px' }}>
                    <h2 style={{ margin: 0, fontSize: '24px', color: '#FFB6C1', fontWeight: 'bold' }}>
                        {isSignUp ? 'SIGN UP' : 'SIGN IN'}
                    </h2>
                    <button onClick={onClose} style={closeButtonStyle}>✕</button>
                </div>

                {error && (
                    <div style={{ padding: '12px', background: 'linear-gradient(135deg, #FFE4E1 0%, #FFD1DC 100%)', border: '2px solid #FFB6C1', borderRadius: '15px', marginBottom: '15px', color: '#FFB6C1', fontSize: '13px', fontWeight: '500' }}>
                        {error}
                    </div>
                )}

                <form onSubmit={handleSubmit}>
                    {isSignUp && (
                        <div style={{ marginBottom: '15px' }}>
                            <label style={{ display: 'block', fontSize: '12px', color: '#FFB6C1', marginBottom: '6px', fontWeight: '500' }}>Name</label>
                            <input
                                type="text"
                                value={name}
                                onChange={(e) => setName(e.target.value)}
                                style={inputStyle}
                                placeholder="Your name (optional)"
                            />
                        </div>
                    )}

                    <div style={{ marginBottom: '15px' }}>
                        <label style={{ display: 'block', fontSize: '12px', color: '#FFB6C1', marginBottom: '6px', fontWeight: '500' }}>Email</label>
                        <input
                            type="email"
                            value={email}
                            onChange={(e) => setEmail(e.target.value)}
                            required
                            style={inputStyle}
                            placeholder="your@email.com"
                        />
                    </div>

                    <div style={{ marginBottom: '20px' }}>
                        <label style={{ display: 'block', fontSize: '12px', color: '#FFB6C1', marginBottom: '6px', fontWeight: '500' }}>Password</label>
                        <input
                            type="password"
                            value={password}
                            onChange={(e) => setPassword(e.target.value)}
                            required
                            minLength={6}
                            style={inputStyle}
                            placeholder="••••••"
                        />
                    </div>

                    <button type="submit" disabled={loading} style={submitButtonStyle}>
                        {loading ? '...' : (isSignUp ? 'SIGN UP' : 'SIGN IN')}
                    </button>
                </form>

                <div style={{ marginTop: '20px', textAlign: 'center', fontSize: '12px', color: '#8B6F7E' }}>
                    {isSignUp ? (
                        <>
                            Already have an account?{' '}
                            <button onClick={() => setIsSignUp(false)} style={linkButtonStyle}>
                                Sign In
                            </button>
                        </>
                    ) : (
                        <>
                            Don't have an account?{' '}
                            <button onClick={() => setIsSignUp(true)} style={linkButtonStyle}>
                                Sign Up
                            </button>
                        </>
                    )}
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

const modalStyle: React.CSSProperties = {
    background: 'linear-gradient(135deg, #fff 0%, #FFE4E1 100%)',
    border: '3px solid #FFB6C1',
    borderRadius: '25px',
    padding: '30px',
    width: '100%',
    maxWidth: '400px',
    boxShadow: '0 15px 50px rgba(255, 105, 180, 0.4)'
};

const inputStyle: React.CSSProperties = {
    width: '100%',
    padding: '12px 16px',
    background: '#fff',
    border: '2px solid #FFB6C1',
    borderRadius: '20px',
    color: '#8B6F7E',
    fontSize: '13px',
    boxSizing: 'border-box',
    boxShadow: '0 2px 8px rgba(255, 182, 193, 0.2)',
    outline: 'none',
    transition: 'all 0.3s ease'
};

const submitButtonStyle: React.CSSProperties = {
    width: '100%',
    padding: '14px',
    background: 'linear-gradient(135deg, #FFB6C1 0%, #FFC0CB 100%)',
    color: '#fff',
    border: 'none',
    borderRadius: '25px',
    fontSize: '14px',
    fontWeight: 'bold',
    cursor: 'pointer',
    transition: 'all 0.3s ease',
    boxShadow: '0 4px 15px rgba(255, 105, 180, 0.4)'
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

const linkButtonStyle: React.CSSProperties = {
    background: 'transparent',
    border: 'none',
    color: '#FFB6C1',
    cursor: 'pointer',
    textDecoration: 'underline',
    fontSize: '12px',
    fontWeight: 'bold',
    transition: 'all 0.3s ease'
};
