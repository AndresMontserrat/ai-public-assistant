// This file contains TypeScript type definitions for the chat application.
export type UIState =  'idle' | 'loading' | 'error' | 'streaming';

// This interface represents a chat message in the application.
export interface ChatMessage {
  id: string;
  sender: 'user' | 'assistant';
  text: string;
}