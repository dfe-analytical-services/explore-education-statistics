import ApiDataSetChangeList from '@admin/pages/release/data/components/ApiDataSetChangeList';
import baseRender from '@common-test/render';
import { screen, within } from '@testing-library/react';
import React, { ReactElement } from 'react';
import { MemoryRouter } from 'react-router';

describe('ApiDataSetChangeList', () => {
  const createItems = (count: number) =>
    Array.from({ length: count }, (_, index) => ({
      key: `item-${index + 1}`,
      content: `Item ${index + 1}`,
    }));

  const render = (ui: ReactElement) =>
    baseRender(<MemoryRouter>{ui}</MemoryRouter>);

  test('renders all items without a toggle when there are 5 or fewer', () => {
    render(
      <ApiDataSetChangeList
        id="test-list"
        itemNamePlural="indicators"
        items={createItems(5)}
      />,
    );

    expect(
      within(screen.getByRole('list')).getAllByRole('listitem'),
    ).toHaveLength(5);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });

  test('collapses lists of more than 5 items to the first 3', () => {
    render(
      <ApiDataSetChangeList
        id="test-list"
        itemNamePlural="indicators"
        items={createItems(6)}
      />,
    );

    expect(
      within(screen.getByRole('list')).getAllByRole('listitem'),
    ).toHaveLength(3);
    expect(
      screen.getByRole('button', { name: 'Show more indicators (3)' }),
    ).toBeInTheDocument();
  });

  test('shows the first 3 items and expands to show the rest', async () => {
    const { user } = render(
      <ApiDataSetChangeList
        id="test-list"
        itemNamePlural="indicators"
        items={createItems(10)}
      />,
    );

    const list = within(screen.getByRole('list'));

    expect(list.getAllByRole('listitem')).toHaveLength(3);

    await user.click(
      screen.getByRole('button', { name: 'Show more indicators (7)' }),
    );

    expect(list.getAllByRole('listitem')).toHaveLength(10);

    await user.click(screen.getByRole('button', { name: 'Hide indicators' }));

    expect(list.getAllByRole('listitem')).toHaveLength(3);
  });

  test('caps the expanded list and links to view all items', async () => {
    const { user } = render(
      <ApiDataSetChangeList
        id="test-list"
        itemNamePlural="indicators"
        items={createItems(30)}
        viewAll={{ text: 'map indicators', to: '/indicators-mapping' }}
      />,
    );

    expect(
      screen.queryByRole('link', { name: /View all/ }),
    ).not.toBeInTheDocument();

    await user.click(
      screen.getByRole('button', { name: 'Show more indicators (22)' }),
    );

    expect(
      within(screen.getByRole('list')).getAllByRole('listitem'),
    ).toHaveLength(25);
    expect(
      screen.getByRole('link', { name: 'View all (30) - map indicators' }),
    ).toHaveAttribute('href', '/indicators-mapping');
  });
});
