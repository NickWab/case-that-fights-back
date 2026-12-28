import '@fontsource/courier-prime/400.css';
import '@fontsource/courier-prime/700.css';
import '@fontsource-variable/literata/index.css';
import '@fontsource-variable/literata/wght-italic.css';
import { createRoot } from 'react-dom/client';
import { App } from './App';
import { startAudio } from './audio/engine';
import { startVoices } from './audio/voice';
import './styles.css';
import './screens.css';

// Size the page to the part of the screen that is actually visible, so an open keyboard never covers the
// question box. iPhones shrink only the "visual viewport" and may scroll it, so both are tracked.
const viewport = window.visualViewport;
if (viewport) {
  let tallest = 0;
  let width = 0;
  const fit = () => {
    if (viewport.scale > 1.05) return;
    if (viewport.width !== width) { width = viewport.width; tallest = 0; }
    tallest = Math.max(tallest, viewport.height);
    const root = document.documentElement;
    root.style.setProperty('--view-height', `${viewport.height}px`);
    root.style.setProperty('--view-top', `${viewport.offsetTop}px`);
    const typing = document.activeElement?.matches('textarea, input:not([type=range]):not([type=checkbox]):not([type=radio])') ?? false;
    root.toggleAttribute('data-keyboard', typing && tallest - viewport.height > 120);
  };
  viewport.addEventListener('resize', fit);
  viewport.addEventListener('scroll', fit);
  document.addEventListener('focusin', () => setTimeout(fit, 50));
  document.addEventListener('focusout', () => setTimeout(fit, 50));
  fit();
}

startAudio();
startVoices();
createRoot(document.getElementById('root')!).render(<App />);
