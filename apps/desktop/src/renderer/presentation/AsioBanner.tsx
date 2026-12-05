import type { AsioSupport } from '@levimixer/protocol';
import type { AsioSuggestionState } from '../application/mixerViewState.ts';
import { useMixerServices } from './MixerContext.tsx';

interface AsioBannerProps {
  readonly asioSupport: AsioSupport;
  readonly suggestion: AsioSuggestionState;
}

export function AsioBanner({ asioSupport, suggestion }: AsioBannerProps) {
  const { store } = useMixerServices();

  if (asioSupport !== 'driverMissing' || suggestion === 'dismissed') {
    return null;
  }

  return (
    <div className="banner banner-info" role="status">
      <span>{messageFor(suggestion)}</span>
      {suggestion === 'openedWebsite' ? (
        <button type="button" className="button" onClick={() => void store.refresh()}>
          Verificar de novo
        </button>
      ) : (
        <button type="button" className="button" onClick={() => void store.openAsioDriverWebsite()}>
          Baixar ASIO4ALL
        </button>
      )}
      <button type="button" className="banner-close" aria-label="Dispensar sugestão de ASIO" onClick={() => store.dismissAsioSuggestion()}>
        ×
      </button>
    </div>
  );
}

function messageFor(suggestion: Exclude<AsioSuggestionState, 'dismissed'>): string {
  switch (suggestion) {
    case 'idle':
      return 'Para tentar uma latência menor, instale um driver ASIO (o ASIO4ALL é gratuito) e escolha a opção “(ASIO)” na entrada e na saída.';
    case 'openedWebsite':
      return 'A página do ASIO4ALL foi aberta no navegador. Depois de instalar, clique em “Verificar de novo”. O painel do ASIO4ALL não precisa ficar aberto: o LeviMixer usa o driver direto.';
  }
}
