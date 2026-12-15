export type RolloverDependentStatus =
  | 'DataFilePending'
  | 'ValidationRequired'
  | 'ValidatedUnchanged'
  | 'ValidatedWithChanges';

export interface RolloverItemStatus {
  status: RolloverDependentStatus;
  pendingDataFileIds: string[];
}
