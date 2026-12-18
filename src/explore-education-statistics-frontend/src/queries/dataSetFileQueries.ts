import dataSetFileService, {
  DataSetFile,
} from '@frontend/services/dataSetFileService';
import { UseQueryOptions } from '@tanstack/react-query';

const dataSetFileQueries = {
  get(dataSetFileId: string): UseQueryOptions<DataSetFile> {
    return {
      queryKey: [dataSetFileId],
      queryFn: () => dataSetFileService.getDataSetFile(dataSetFileId),
    };
  },
} as const;

export default dataSetFileQueries;
