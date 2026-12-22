import styles from '@admin/hooks/useRolloverHighlight.module.scss';
import useQueryParams from '@admin/hooks/useQueryParams';
import { useEffect, useRef } from 'react';

interface Options {
  queryParam: string;
  getElementId: (id: string) => string;
  ready: boolean;
}

export default function useRolloverHighlight({
  queryParam,
  getElementId,
  ready,
}: Options) {
  const queryParams = useQueryParams<Record<string, string | string[]>>();
  const param = queryParams[queryParam];
  const hasHighlighted = useRef(false);

  useEffect(() => {
    if (!ready || !param || hasHighlighted.current) {
      return;
    }

    const elements = (Array.isArray(param) ? param.join(',') : param)
      .split(',')
      .filter(Boolean)
      .map(id => document.getElementById(getElementId(id)))
      .filter((element): element is HTMLElement => element !== null)
      .sort((a, b) =>
        // eslint-disable-next-line no-bitwise
        a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING
          ? -1
          : 1,
      );

    if (elements.length === 0) {
      return;
    }

    hasHighlighted.current = true;

    const [firstElement] = elements;
    firstElement.scrollIntoView({ behavior: 'smooth', block: 'center' });
    firstElement
      .querySelector<HTMLElement>('button, a[href]')
      ?.focus({ preventScroll: true });

    elements.forEach(element => {
      element.classList.add(styles.highlight);
      element.addEventListener(
        'animationend',
        () => element.classList.remove(styles.highlight),
        { once: true },
      );
    });
  }, [getElementId, param, ready]);
}
