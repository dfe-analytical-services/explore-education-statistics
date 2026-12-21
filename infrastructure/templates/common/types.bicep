@export()
type IpRange = {
  name: string
  cidr: string
}

@export()
type FirewallRule = {
  name: string
  cidr: string
  priority: int
  tag: string

  @description('Optional header matches that must also be satisfied for this rule to allow a request.')
  headers: object?
}

@export()
type DayOfWeek = 'Monday' | 'Tuesday' | 'Wednesday' | 'Thursday' | 'Friday' | 'Saturday' | 'Sunday'

@export()
type WeekOfMonth = 'First' | 'Second' | 'Third' | 'Fourth' | 'Last'

@export()
type MonthOfYear =
  | 'January'
  | 'February'
  | 'March'
  | 'April'
  | 'May'
  | 'June'
  | 'July'
  | 'August'
  | 'September'
  | 'October'
  | 'November'
  | 'December'

@export()
type ConnectionString = {
  name: string
  connectionString: string
  type:
    | 'SQLAzure'
    | 'Custom'
    | 'PostgreSQL'
}

@export()
type SubnetReference = {
  name: string
  id: string
}

@export()
@description('The tags to put on every resource, from the resourceTags variable in the Common variable group. Any other tags in it are passed through as they are.')
type ResourceTags = {
  @description('The cost centre identifying value provided by the Service Owner. Otherwise populate with Unknown.')
  CostCentre: string

  @description('The Department name tag value e.g. Data Directorate')
  Department: string

  @description('The solution name that the component is a part of e.g. EDAP, LDS, EES')
  Solution: string

  @description('The name of the Service or Application Owner in the SURNAME, Firstname format e.g. SINCLAIR, Paul / SHELBY, Laura')
  ServiceOwner: string

  @description('The name of the user who created these resources in the SURNAME, Firstname format e.g. RULER, Paul')
  CreatedBy: string

  @description('The URL of the repo containing the deployment script for the component')
  DeploymentRepoUrl: string

  @description('The service offering. Mandatory in the ELZ.')
  'Service Offering': string?

  @description('The product. Mandatory in the ELZ.')
  Product: string?
}
