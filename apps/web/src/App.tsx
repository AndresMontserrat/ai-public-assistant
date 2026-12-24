import React, { useState, useRef } from 'react';
import ReactMarkdown from 'react-markdown';
import type { ChatMessage, UIState } from './types/chat';
import { streamChat } from './services/api';
import './App.css';

export const App: React.FC = () => {
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [inputValue, setInputValue] = useState<string>('');
  const [uiState, setUIState] = useState<UIState>('idle');
  const abortControllerRef = useRef<AbortController | null>(null);

  const handleSendMessage = async (e: React.SubmitEvent<HTMLFormElement>) => {
    e.preventDefault();
    if (!inputValue.trim() || uiState !== 'idle') return;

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

    setMessages((prev) => [...prev, userMessage, assistantMessage]);
    setInputValue('');
    setUIState('loading');

    const abortController = new AbortController();
    abortControllerRef.current = abortController;

    try {
      await streamChat(
        userMessage.text,
        (token) => {
          setUIState('streaming');
          setMessages((prev) =>
            prev.map((msg) =>
              msg.id === assistantMessage.id
                ? { ...msg, text: msg.text + token }
                : msg,
            ),
          );
        },
        abortController.signal,
      );
      setUIState('idle');
    } catch (error: unknown) {
      if (error instanceof Error && error.name === 'AbortError') {
        setUIState('idle');
      } else {
        console.error('Error streaming chat:', error);
        setUIState('error');
      }
    } finally {
      abortControllerRef.current = null;
    }
  };

  const handleCancel = () => {
    abortControllerRef.current?.abort();
    setUIState('idle');
  };

  return (
    <div className="site-shell">
      <header className="site-header">
        <div className="site-header__inner">
          <span className="site-brand__mark" aria-hidden="true">
            B
          </span>
          <div className="site-brand">
            <h1 className="site-brand__title">Asistent de Dades Públiques</h1>
            <p className="site-brand__description">
              Consultes sobre Betxí · valencià, castellà o anglés · Respostes
              basades en dades públiques oficials
            </p>
          </div>
        </div>
      </header>

      <main className="chat-app">
        <section className="chat-panel" aria-label="Conversa amb l'assistent">
          <div className="chat-messages" aria-live="polite">
            {messages.length === 0 ? (
              <div className="chat-empty">
                <span className="chat-empty__mark" aria-hidden="true">
                  ?
                </span>
                <p>
                  Fes una pregunta sobre gestions a Betxí i obtindràs una
                  resposta basada en dades públiques oficiales.
                </p>
              </div>
            ) : (
              messages.map((msg) => (
                <div
                  key={msg.id}
                  className={`chat-message chat-message--${msg.sender}`}
                >
                  <div className="chat-message__content">
                    {msg.sender === 'assistant' && msg.text ? (
                      <div className="assistant-markdown">
                        <ReactMarkdown>{msg.text}</ReactMarkdown>
                      </div>
                    ) : (
                      msg.text ||
                      (msg.sender === 'assistant' && uiState === 'loading'
                        ? '...'
                        : '')
                    )}
                  </div>
                </div>
              ))
            )}
          </div>

          <form className="chat-form" onSubmit={handleSendMessage}>
            <input
              className="chat-form__input"
              type="text"
              aria-label="Pregunta en valencià, castellà o anglés"
              placeholder="Pregunta en valencià, castellà o anglés"
              value={inputValue}
              onChange={(e) => setInputValue(e.target.value)}
              disabled={uiState !== 'idle'}
            />
            {uiState === 'idle' || uiState === 'error' ? (
              <button
                className="chat-form__button"
                type="submit"
                disabled={!inputValue.trim()}
              >
                Enviar
              </button>
            ) : (
              <button
                className="chat-form__button chat-form__button--cancel"
                type="button"
                onClick={handleCancel}
              >
                Cancelar
              </button>
            )}
          </form>
        </section>
      </main>
    </div>
  );
};

export default App;
