import { staticAverageGreaterThanZero, staticMaxGreaterThanZero, staticTotalGreaterThanZero } from '../alerts/staticAlertConfig.bicep'
import { fastEvaluation } from '../alerts/evaluation-config.bicep'

@description('Name used to prefix the names of the alerts for the target database. Unique across SQL Servers.')
param alertsResourceName string

@description('Name used to prefix the deployment names for the target database. Kept short, as deployment names are limited to 64 characters.')
param deploymentNamePrefix string

@description('Resource id of the database that these alerts are being applied to. Passed as the id of every alert.')
param databaseId string

@description('Name of the Action Group that receives alerts.')
param alertsGroupName string

@description('Whether to create or update Azure Monitor alerts during this deploy')
param deployAlerts bool

@description('Tags for the resources')
param tagValues object

module cpuPercentAlert '../alerts/staticMetricAlert.bicep' = if (deployAlerts) {
  name: '${deploymentNamePrefix}CpuPercentAlertDeploy'
  params: {
    resourceName: alertsResourceName
    id: databaseId
    resourceMetric: {
      resourceType: 'Microsoft.Sql/servers/databases'
      metric: 'cpu_percent'
    }
    config: {
      ...staticAverageGreaterThanZero
      ...fastEvaluation
      nameSuffix: 'cpu-percent'
      threshold: '85'
    }
    alertsGroupName: alertsGroupName
    tagValues: tagValues
  }
}

module dataIoPercentAlert '../alerts/staticMetricAlert.bicep' = if (deployAlerts) {
  name: '${deploymentNamePrefix}DataIoPercentAlertDeploy'
  params: {
    resourceName: alertsResourceName
    id: databaseId
    resourceMetric: {
      resourceType: 'Microsoft.Sql/servers/databases'
      metric: 'physical_data_read_percent'
    }
    config: {
      ...staticAverageGreaterThanZero
      ...fastEvaluation
      nameSuffix: 'data-io-percent'
      threshold: '85'
    }
    alertsGroupName: alertsGroupName
    tagValues: tagValues
  }
}

module failedConnectionsAlert '../alerts/staticMetricAlert.bicep' = if (deployAlerts) {
  name: '${deploymentNamePrefix}FailedConnectionsAlertDeploy'
  params: {
    resourceName: alertsResourceName
    id: databaseId
    resourceMetric: {
      resourceType: 'Microsoft.Sql/servers/databases'
      metric: 'connection_failed'
    }
    config: {
      ...staticTotalGreaterThanZero
      ...fastEvaluation
      nameSuffix: 'failed-connections'
    }
    alertsGroupName: alertsGroupName
    tagValues: tagValues
  }
}

module deadlockAlert '../alerts/staticMetricAlert.bicep' = if (deployAlerts) {
  name: '${deploymentNamePrefix}DeadlockAlertDeploy'
  params: {
    resourceName: alertsResourceName
    id: databaseId
    resourceMetric: {
      resourceType: 'Microsoft.Sql/servers/databases'
      metric: 'deadlock'
    }
    config: {
      ...staticTotalGreaterThanZero
      ...fastEvaluation
      nameSuffix: 'deadlock'
    }
    alertsGroupName: alertsGroupName
    tagValues: tagValues
  }
}

module dataSpaceUsedPercentAlert '../alerts/staticMetricAlert.bicep' = if (deployAlerts) {
  name: '${deploymentNamePrefix}DataSpaceUsedPercentAlertDeploy'
  params: {
    resourceName: alertsResourceName
    id: databaseId
    resourceMetric: {
      resourceType: 'Microsoft.Sql/servers/databases'
      metric: 'storage_percent'
    }
    config: {
      ...staticMaxGreaterThanZero
      ...fastEvaluation
      nameSuffix: 'data-space-used-percent'
      threshold: '85'
    }
    alertsGroupName: alertsGroupName
    tagValues: tagValues
  }
}

module dataSpaceUsedPercentUrgentAlert '../alerts/staticMetricAlert.bicep' = if (deployAlerts) {
  name: '${deploymentNamePrefix}DataSpaceUrgentAlertDeploy'
  params: {
    resourceName: alertsResourceName
    id: databaseId
    resourceMetric: {
      resourceType: 'Microsoft.Sql/servers/databases'
      metric: 'storage_percent'
    }
    config: {
      ...staticMaxGreaterThanZero
      ...fastEvaluation
      nameSuffix: 'data-space-used-percent-urgent'
      threshold: '95'
      severity: 'Critical'
    }
    alertsGroupName: alertsGroupName
    tagValues: tagValues
  }
}

module blockedByFirewallAlert '../alerts/staticMetricAlert.bicep' = if (deployAlerts) {
  name: '${deploymentNamePrefix}BlockedByFirewallAlertDeploy'
  params: {
    resourceName: alertsResourceName
    id: databaseId
    resourceMetric: {
      resourceType: 'Microsoft.Sql/servers/databases'
      metric: 'blocked_by_firewall'
    }
    config: {
      ...staticTotalGreaterThanZero
      ...fastEvaluation
      nameSuffix: 'blocked-by-firewall'
    }
    alertsGroupName: alertsGroupName
    tagValues: tagValues
  }
}
