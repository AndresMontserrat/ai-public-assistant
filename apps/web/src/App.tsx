import React, { useState, useRef } from 'react'; 
import ReactMarkdown from 'react-markdown';
import type { ChatMessage, UIState } from './types/chat'; 
import { streamChat } from './services/api';
import './App.css';

export const App: React.FC = () => {
  // Initialize state for messages, input value, and UI state
  const [messages, setMessages] = useState<ChatMessage[]>([]); 
  const [inputValue, setInputValue] = useState<string>(''); 
  const [uiState, setUIState] = useState<UIState>('idle'); 
  // Use a ref to hold the current AbortController for canceling requests
  const abortControllerRef = useRef<AbortController | null>(null);

  // Handle sending a message when the form is submitted
  const handleSendMessage = async (e: React.SubmitEvent<HTMLFormElement>) => {
    e.preventDefault();
    if (!inputValue.trim() || uiState !== 'idle') return;
    
    // Create user and assistant messages
    const userMessage: ChatMessage = {
      id: Date.now().toString(),
      sender: 'user',
      text: inputValue.trim(),
    };
    const assistantMessage: ChatMessage = {
      id: (Date.now() + 1).toString(),
      sender: 'assistant',
      text: '',
    };
    // Update the state with the new messages and reset the input
    setMessages((prev) => [...prev, userMessage, assistantMessage]);
    // Set the UI state to loading and clear the input
    setInputValue('');
    // Set the UI state to loading
    setUIState('loading');

    // Create a new AbortController for this request
    const abortController = new AbortController();
    abortControllerRef.current = abortController;

    try {
      // Stream the chat response from the API
      await streamChat(
        userMessage.text,
        (token) => {
          // Update the UI state to streaming and append each token to the assistant message
          setUIState('streaming');
          setMessages((prev) =>
            prev.map((msg) =>
              msg.id === assistantMessage.id
                ? { ...msg, text: msg.text + token }
                : msg
            )
          );
        },
        // Use the abort signal from the AbortController
        abortControllerRef.current.signal
      );
      // Set the UI state back to idle after streaming is complete
      setUIState('idle');
    } catch (error: unknown) {
      if (error instanceof Error && error.name === 'AbortError') {
        console.log('Request was aborted');
        setUIState('idle');
      } else {
        console.error('Error streaming chat:', error);
        setUIState('error');
      }
    } finally {
      // Clear the abort controller reference after the request is complete
      abortControllerRef.current = null;
    }
  };

  // Handle aborting the request when the user clicks the cancel button
  const handleCancel = () => { 
    abortControllerRef.current?.abort(); 
    setUIState('idle'); 
  };

  return (
    <>
    <div 
      style={{ 
        maxWidth: '700px', 
        margin: '40px auto', 
        fontFamily: 'system-ui, sans-serif', 
        padding: '0 20px' 
      }}>
      <header 
        style={{ 
          textAlign: 'center', 
          marginBottom: '20px' 
        }}>
        <h1 
          style={{ 
            fontSize: '1.5rem', 
            margin: 0, 
            color: '#0f172a' 
          }}>Asistent de Dades Públiques</h1>
        <p 
          style={{ color: '#64748b', 
          fontSize: '0.9rem', 
          margin: '4px 0 0' 
          }}> 
          Consultes sobre Betxí · valencià, castellà o anglés · Respostes basades en dades públiques oficials
        </p>
      </header>
    </div>
    <div 
      style={{ 
        minHeight: '350px', 
        maxHeight: '500px', 
        overflowY: 'auto', 
        border: '1px solid #e2e8f0', 
        borderRadius: '8px', 
        padding: '16px', 
        backgroundColor: '#f8fafc', 
        marginBottom: '16px',
      }}>
      {messages.length === 0 ? (
        <p 
          style={{ color: '#64748b', textAlign: 'center', marginTop: '140px' }}>
          Fes una pregunta sobre gestions a Betxí i obtindràs una resposta basada en dades públiques oficiales.
        </p>
      ): messages.map((msg) => (
        <div 
        key={msg.id} 
        style={{ 
          display: 'flex',
          justifyContent: msg.sender === 'user' ? 'flex-end' : 'flex-start',
          marginBottom: '12px',
          backgroundColor: msg.sender === 'user' ? '#e0f2fe' : '#f1f5f9',
        }}>
          <div
            style={{
              maxWidth: '70%',
              padding: '10px 14px',
              borderRadius: '12px',
              backgroundColor: msg.sender === 'user' ? '#38bdf8' : '#f1f5f9',
              color: msg.sender === 'user' ? '#ffffff' : '#0f172a',
              boxShadow: msg.sender === 'assistant' ? '0 1px 3px rgba(0,0,0,0.08)' : 'none',
              whiteSpace: msg.sender === 'user' ? 'pre-wrap' : 'normal',
              lineHeight: '1.5',
              textAlign: msg.sender === 'user' ? 'right' : 'left',
            }}>
            {msg.sender === 'assistant' && msg.text ? (
              <div className="assistant-markdown">
                <ReactMarkdown>{msg.text}</ReactMarkdown>
              </div>
            ) : msg.text || (msg.sender === 'assistant' && uiState === 'loading' ? '...' : '')}
          </div>
        </div>
      ))}
    </div>
    <form 
      onSubmit={handleSendMessage} 
      style={{ display: 'flex', gap: '8px' }}>
      <input
        type="text"
        aria-label="Pregunta en valencià, castellà o anglés"
        placeholder="Pregunta en valencià, castellà o anglés"
        value={inputValue}
        onChange={(e) => setInputValue(e.target.value)}
        disabled={uiState !== 'idle'}
        style={{
          flex: 1,
          padding: '10px 14px',
          border: '1px solid #e2e8f0',
          borderRadius: '8px',
          backgroundColor: '#ffffff',
          color: '#0f172a',
          fontSize: '1rem',
          lineHeight: '1.5'
        }}
      />
      {uiState === 'idle' || uiState === 'error' ? (
        <button
          type="submit"
          disabled={!inputValue.trim()}
          style={{
            padding: '10px 14px',
            border: 'none',
            borderRadius: '8px',
            backgroundColor: '#38bdf8',
            color: '#ffffff',
            fontSize: '1rem',
            cursor: inputValue.trim() ? 'pointer' : 'not-allowed',
            opacity: inputValue.trim() ? 1 : 0.5,
          }}
        >
          Enviar
        </button>
      ) : (
        <button
          type="button"
          onClick={handleCancel}
          style={{
            padding: '10px 14px',
            border: 'none',
            borderRadius: '8px',
            backgroundColor: '#f87171',
            color: '#ffffff',
            fontSize: '1rem',
            cursor: 'pointer',
          }}
          >
          Cancelar
        </button>
      )}
      </form>
    </>
  )
}

export default App;