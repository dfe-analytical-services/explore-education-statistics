import useRolloverHighlight from '@admin/hooks/useRolloverHighlight';
import { render, screen } from '@testing-library/react';
import React from 'react';
import { MemoryRouter } from 'react-router';

describe('useRolloverHighlight', () => {
  const scrollIntoView = jest.fn();

  beforeEach(() => {
    Element.prototype.scrollIntoView = scrollIntoView;
  });

  function TestRows({ ready }: { ready: boolean }) {
    useRolloverHighlight({
      queryParam: 'highlightThing',
      getElementId: id => `row-${id}`,
      ready,
    });

    return (
      <table>
        <tbody>
          {['a', 'b', 'c'].map(id => (
            <tr data-testid={`row-${id}`} id={`row-${id}`} key={id}>
              <td>
                <button type="button">Action {id}</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    );
  }

  function renderRows(search: string, ready = true) {
    return render(
      <MemoryRouter initialEntries={[`/${search}`]}>
        <TestRows ready={ready} />
      </MemoryRouter>,
    );
  }

  test('highlights every listed row, and scrolls to and focuses the first one on the page', () => {
    // Listed out of page order, so row a is first on the page.
    renderRows('?highlightThing=b,a');

    expect(screen.getByTestId('row-a')).toHaveClass('highlight');
    expect(screen.getByTestId('row-b')).toHaveClass('highlight');
    expect(screen.getByTestId('row-c')).not.toHaveClass('highlight');

    expect(scrollIntoView).toHaveBeenCalledTimes(1);
    expect(scrollIntoView.mock.contexts[0]).toBe(screen.getByTestId('row-a'));
    expect(scrollIntoView).toHaveBeenCalledWith({
      behavior: 'smooth',
      block: 'center',
    });

    expect(screen.getByRole('button', { name: 'Action a' })).toHaveFocus();
  });

  test('ignores ids that have no row', () => {
    renderRows('?highlightThing=missing,c');

    expect(screen.getByTestId('row-c')).toHaveClass('highlight');
    expect(scrollIntoView.mock.contexts[0]).toBe(screen.getByTestId('row-c'));
  });

  test('waits until the rows are ready', () => {
    const { rerender } = renderRows('?highlightThing=a', false);

    expect(screen.getByTestId('row-a')).not.toHaveClass('highlight');
    expect(scrollIntoView).not.toHaveBeenCalled();

    rerender(
      <MemoryRouter initialEntries={['/?highlightThing=a']}>
        <TestRows ready />
      </MemoryRouter>,
    );

    expect(screen.getByTestId('row-a')).toHaveClass('highlight');
  });

  test('does nothing without the query param', () => {
    renderRows('');

    expect(screen.getByTestId('row-a')).not.toHaveClass('highlight');
    expect(scrollIntoView).not.toHaveBeenCalled();
  });

  test('removes the highlight once its animation ends', () => {
    renderRows('?highlightThing=a');

    const row = screen.getByTestId('row-a');
    row.dispatchEvent(new Event('animationend'));

    expect(row).not.toHaveClass('highlight');
  });
});
