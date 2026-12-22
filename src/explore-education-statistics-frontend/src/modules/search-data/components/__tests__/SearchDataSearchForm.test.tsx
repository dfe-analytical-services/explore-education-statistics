import SearchDataSearchForm from '@frontend/modules/search-data/components/SearchDataSearchForm';
import _dataSetService from '@frontend/services/azureDataSetService';
import _publicationService from '@frontend/services/azurePublicationService';
import { render, screen, within } from '@testing-library/react';
import React from 'react';
import noop from 'lodash/noop';
import userEvent from '@testing-library/user-event';
import { testPublicationSuggestions } from '@frontend/modules/find-statistics/__tests__/__data__/testPublicationSuggestions';
import { testDataSetSuggestions } from '@frontend/modules/search-data/__tests__/__data__/testDataSetSuggestions';

jest.mock('@azure/search-documents', () => ({
  SearchClient: jest.fn(),
  AzureKeyCredential: jest.fn(),
  odata: jest.fn(),
}));

jest.mock('@frontend/services/azurePublicationService');
const publicationService = _publicationService as jest.Mocked<
  typeof _publicationService
>;
jest.mock('@frontend/services/azureDataSetService');
const dataSetService = _dataSetService as jest.Mocked<typeof _dataSetService>;

describe('SearchDataSearchForm', () => {
  test('renders correctly', () => {
    render(<SearchDataSearchForm onSubmit={noop} />);
    expect(screen.getByRole('combobox')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Search' })).toBeInTheDocument();
    // N.b checking by 'not.toBeVisible' doesn't work as Jest isn't loading the global CSS
    expect(screen.getByRole('listbox')).toHaveClass(
      'autocomplete__menu--hidden',
    );
  });

  test('calls onSubmit when submitted', async () => {
    publicationService.suggestPublications.mockResolvedValue(
      testPublicationSuggestions,
    );
    const handleSubmit = jest.fn();
    render(<SearchDataSearchForm onSubmit={handleSubmit} />);
    await userEvent.type(screen.getByRole('combobox'), 'find me');
    await userEvent.click(screen.getByRole('button', { name: 'Search' }));
    expect(handleSubmit).toHaveBeenCalledWith('find me');
  });

  test('shows suggestions when entered term is at least 3 characters with results', async () => {
    publicationService.suggestPublications.mockResolvedValue(
      testPublicationSuggestions,
    );
    render(<SearchDataSearchForm onSubmit={noop} />);
    await userEvent.type(screen.getByRole('combobox'), 'find me');
    expect(screen.getByRole('listbox')).not.toHaveClass(
      'autocomplete__menu--hidden',
    );
    const listItems = screen.getAllByRole('option');
    expect(listItems).toHaveLength(3);
    expect(within(listItems[0]).getAllByText('Publication')).toHaveLength(2);
  });

  test('searches datasets when isSearchDataSets is true', async () => {
    dataSetService.suggestDatasets.mockResolvedValue(testDataSetSuggestions);
    render(<SearchDataSearchForm onSubmit={noop} isSearchDataSets />);
    await userEvent.type(screen.getByRole('combobox'), 'find me');
    expect(screen.getByRole('listbox')).not.toHaveClass(
      'autocomplete__menu--hidden',
    );
    const listItems = screen.getAllByRole('option');
    expect(listItems).toHaveLength(2);
    expect(within(listItems[0]).getAllByText('Data set')).toHaveLength(2);
    expect(
      within(listItems[0]).queryByText('Publication'),
    ).not.toBeInTheDocument();
  });

  test('does not show suggestions when entered term is at least 3 characters with no results', async () => {
    publicationService.suggestPublications.mockResolvedValue([]);
    render(<SearchDataSearchForm onSubmit={noop} />);
    await userEvent.type(screen.getByRole('combobox'), 'find me');
    expect(screen.getByRole('listbox')).toHaveClass(
      'autocomplete__menu--hidden',
    );
  });

  test("doesn't show suggestions when entered term is less than 3 characters", async () => {
    render(<SearchDataSearchForm onSubmit={noop} />);
    await userEvent.type(screen.getByRole('combobox'), 'fi');
    expect(screen.getByRole('listbox')).toHaveClass(
      'autocomplete__menu--hidden',
    );
  });

  test('submits the form when enter is pressed', async () => {
    publicationService.suggestPublications.mockResolvedValue(
      testPublicationSuggestions,
    );
    const handleSubmit = jest.fn();
    render(<SearchDataSearchForm onSubmit={handleSubmit} />);
    await userEvent.type(screen.getByRole('combobox'), 'find me');
    await userEvent.keyboard('[Enter]');
    expect(handleSubmit).toHaveBeenCalledWith('find me');
  });

  test('trims whitespace from the submitted search term', async () => {
    publicationService.suggestPublications.mockResolvedValue([]);
    const handleSubmit = jest.fn();
    render(<SearchDataSearchForm onSubmit={handleSubmit} />);
    await userEvent.type(screen.getByRole('combobox'), ' find me ');
    await userEvent.click(screen.getByRole('button', { name: 'Search' }));
    expect(handleSubmit).toHaveBeenCalledWith('find me');
  });

  test('trims whitespace from the search term when enter is pressed with suggestions showing', async () => {
    publicationService.suggestPublications.mockResolvedValue(
      testPublicationSuggestions,
    );
    const handleSubmit = jest.fn();
    render(<SearchDataSearchForm onSubmit={handleSubmit} />);
    await userEvent.type(screen.getByRole('combobox'), ' find me ');
    expect(screen.getAllByRole('option')).toHaveLength(3);
    await userEvent.keyboard('[Enter]');
    expect(handleSubmit).toHaveBeenCalledWith('find me');
    expect(handleSubmit).not.toHaveBeenCalledWith(' find me ');
  });

  describe('when fromHomepage is true', () => {
    // jsdom doesn't implement native form navigation, so stop it here.
    // React's submit handler still runs as it listens at the root.
    const preventNativeSubmit = () => {
      const form = document.querySelector<HTMLFormElement>('#searchForm')!;
      form.addEventListener('submit', event => event.preventDefault());
    };

    const getSortByInput = () =>
      document.querySelector<HTMLInputElement>('input[name="sortBy"]')!;

    test('renders the sortBy input with a value of relevance', () => {
      render(
        <SearchDataSearchForm
          action="/find-statistics"
          method="get"
          fromHomepage
        />,
      );

      expect(getSortByInput()).toHaveValue('relevance');
      expect(getSortByInput()).toBeEnabled();
    });

    test('submits sortBy when there is a search term', async () => {
      publicationService.suggestPublications.mockResolvedValue([]);

      render(
        <SearchDataSearchForm
          action="/find-statistics"
          method="get"
          fromHomepage
        />,
      );
      preventNativeSubmit();

      await userEvent.type(screen.getByRole('combobox'), 'find me');
      await userEvent.click(screen.getByRole('button', { name: 'Search' }));

      expect(getSortByInput()).toBeEnabled();
    });

    test('does not submit sortBy when there is no search term', async () => {
      render(
        <SearchDataSearchForm
          action="/find-statistics"
          method="get"
          fromHomepage
        />,
      );
      preventNativeSubmit();

      await userEvent.click(screen.getByRole('button', { name: 'Search' }));

      expect(getSortByInput()).toBeDisabled();
    });

    test('does not submit sortBy when the search term is only whitespace', async () => {
      publicationService.suggestPublications.mockResolvedValue([]);

      render(
        <SearchDataSearchForm
          action="/find-statistics"
          method="get"
          fromHomepage
        />,
      );
      preventNativeSubmit();

      await userEvent.type(screen.getByRole('combobox'), '   ');
      await userEvent.click(screen.getByRole('button', { name: 'Search' }));

      expect(getSortByInput()).toBeDisabled();
    });
  });
});
