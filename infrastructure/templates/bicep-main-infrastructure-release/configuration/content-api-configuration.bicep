import { AppServicePlanSku } from '../../common/components/app-service-plan/types.bicep'

@export()
type ContentApiConfig = {

  @description('App Service SKU')
  appServiceSku: AppServicePlanSku?

  @description('''
  Whether to restrict the Content API App Service origin to requests routed through this environment's Azure
  Front Door profile. Set to false until the custom domain routes through Front Door.
  ''')
  restrictOriginToFrontDoor: bool?
}

var defaultConfig = {
  appServiceSku: {
    tier: 'PremiumV2'
    name: 'P1V2'
  }
  restrictOriginToFrontDoor: true
}

@export()
func mergeContentApiConfig(overridden ContentApiConfig) ContentApiConfig =>
  union(defaultConfig, overridden)
