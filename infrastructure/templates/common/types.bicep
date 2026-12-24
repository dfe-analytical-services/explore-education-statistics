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
@description('An entry in the "ipSecurityRestrictions" property of an App Service or Function App site config.')
type IpSecurityRestriction = {
  name: string
  ipAddress: string
  action: 'Allow' | 'Deny'
  tag: string
  priority: int

  @description('Optional header matches that must also be satisfied for this rule to apply to a request.')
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
