import { abbreviations } from 'abbreviations.bicep'
import { elzAbbreviations } from 'abbreviations-elz.bicep'
import { eventTopics } from 'eventTopics.bicep'

@export()
@description('Identifies the environment that resource names are being generated for.')
type ResourceNamingContext = {
  @description('Identifier for resources in this environment, used as a prefix for all resources e.g. s101d01.')
  environmentIdentifier: string

  @description('Name of this environment e.g. Development, Test.')
  environmentName: string

  @description('Whether to use the naming convention for the DfE Enterprise Landing Zone (ELZ) subscriptions rather than the legacy one. Defaults to false.')
  elz: bool?
}

@export()
type ResourceNames = {
  acr: {
    serverName: string
  }
  admin: {
    identity: string
    appService: string
    appServicePlan: string
    appInsights: string
    signalRName: string
  }
  analytics: {
    identity: string
    functionApp: string
    appServicePlan: string
    appInsights: string
    functionStorageAccount: string
    storage: {
      storageAccountName: string
      fileShareName: string
    }
  }
  applicationGateway: {
    applicationGateway: string
    managedIdentity: string
    publicIpAddress: string
    frontendIpConfig: string
    globalWafPolicy: string
    sites: {
      publicSite: {
        backend: string
        route: string
        site: string
      }
      publicApi: {
        backend: string
        route: string
        site: string
        wafPolicy: string
        rewriteSet: string
      }
      publicApiDocs: {
        backend: string
        // Path rules on the Public API's route that serve the docs site.
        pathRules: {
          backend: string
          rootRedirect: string
        }
      }
    }
  }
  backups: {
    backupVault: string
    backupVaultBlobsPolicy: string
    backupVaultPsqlFlexibleServerPolicy: string
    recoveryServicesVault: string
  }
  containerAppEnvironment: string
  contentApi: {
    identity: string
    appService: string
    appServicePlan: string
    appInsights: string
  }
  dataApi: {
    identity: string
    appService: string
    appServicePlan: string
    appInsights: string
  }
  dataFactory: string
  frontDoor: {
    frontDoorName: string
    defaultEndpoint: {
      endpointName: string
    }
    wafPolicy: string
    wafSecurityPolicy: string
    publicSite: {
      customDomain: string
      originGroup: string
      origin: string
      route: string
    }
    contentApi: {
      customDomain: string
      originGroup: string
      origin: string
      route: string
      allFilesCacheRoute: string
    }
  }
  importer: {
    identity: string
    functionApp: string
    appServicePlan: string
    appInsights: string
    storageAccount: string
  }
  nlSearch: {
    identity: string
    functionApp: string
    appServicePlan: string
    functionStorageAccount: string
  }
  notifier: {
    identity: string
    functionApp: string
    appServicePlan: string
    appInsights: string
    storageAccount: string
  }
  publicApi: {
    apiApp: string
    apiAppIdentity: string
    appInsights: string
    docsApp: string
    processor: {
      functionApp: string
      appServicePlan: string
      identity: string
      storageAccountsPrefix: string
    }
    storage: {
      storageAccount: string
      fileShare: string
    }
  }
  publicSite: {
    identity: string
    appService: string
    appServicePlan: string
    appInsights: string
  }
  publisher: {
    identity: string
    functionApp: string
    appServicePlan: string
    appInsights: string
    storageAccount: string
  }
  screener: {
    identity: string
    functionApp: string
    appServicePlan: string
    appInsights: string
    functionStorageAccount: string
    logsStorageAccount: string
    logsFileShare: string
  }
  search: {
    service: string
    storageAccount: string
    appInsights: string
  }
  searchDocs: {
    identity: string
    functionApp: string
    appServicePlan: string
    functionStorageAccount: string
    eventSubscriptions: {
      publicationArchived: string
      publicationChanged: string
      publicationDeleted: string
      publicationLatestPublishedReleaseReordered: string
      publicationRestored: string
      releaseSlugChanged: string
      releaseVersionPublished: string
      themeChanged: string
    }
  }
  storageAccounts: {
    core: string
    public: string
    logging: string
  }
  vnet: {
    vnet: string

    @description('The resource group that the VNet is deployed within. In legacy, this is the environment\'s own resource group. In ELZ, this is a core resource group created by the the platform team. The VNet is created for us, and we add our subnets to it.')
    resourceGroup: string

    // Several private endpoint roles can name the same subnet. In the ELZ subscriptions they all share one.
    subnets: {
      // Core shared infrastructure subnets.
      applicationGateway: string
      eventGridCustomTopicPrivateEndpoints: string

      // Core application subnets.
      admin: string
      contentApi: string
      dataApi: string
      importer: string
      notifier: string
      publisher: string
      sqlServerPrivateEndpoints: string
      publicSitePrivateEndpoints: string

      @description('The one subnet that every private endpoint shares. Only in the ELZ subscriptions, where each private endpoint role below also names it.')
      privateEndpoints: string?

      @description('The Public Site\'s integration subnet. Only in the ELZ subscriptions, where the Public Site can then access other resources across the VNet.')
      publicSite: string?

      // Screener subnets.
      screenerFunctionApp: string
      screenerStoragePrivateEndpoints: string

      // Public API subnets.
      publicApiDataProcessor: string
      publicApiDataProcessorPrivateEndpoints: string
      publicApiStoragePrivateEndpoints: string
      containerAppEnvironment: string
      psqlFlexibleServer: string

      // NL Search subnets.
      nlSearchFunctionApp: string
      nlSearchFunctionAppPrivateEndpoints: string

      // Search subnets.
      searchDocsFunctionApp: string
      searchDocsFunctionAppPrivateEndpoints: string
      searchStoragePrivateEndpoints: string

      // Analytics subnets.
      analyticsFunctionApp: string
      analyticsStoragePrivateEndpoints: string
    }

    @description('The NSG for each subnet, in our own resource group rather than the VNet\'s. Only in the ELZ subscriptions, which reject a subnet without one. Every private endpoint role shares privateEndpoints.')
    networkSecurityGroups: {
      applicationGateway: string
      admin: string
      contentApi: string
      dataApi: string
      importer: string
      notifier: string
      publisher: string
      privateEndpoints: string
      publicSite: string
      screenerFunctionApp: string
      publicApiDataProcessor: string
      containerAppEnvironment: string
      nlSearchFunctionApp: string
      searchDocsFunctionApp: string
      analyticsFunctionApp: string
    }?
  }
  keyVault: {
    keyVault: string
    keys: {
      dataProtection: string
    }
    certificates: {
      publicSite: string
      contentApiFrontDoor: string
      publicApiAppGateway: string
    }
    secrets: {
      acr: {
        dockerPullUsername: string
        dockerPullPassword: string
        dockerRegistryServerDomain: string
      }
      admin: {
        adminSignalrConnectionString: string
        adminGovUkNotifyApiKey: string
        databaseUserPassword: string
        openIdConnectClientId: string
        openIdConnectAuthority: string
        openIdConnectValidAudience: string
        openIdConnectValidIssuers: string
        openIdConnectFullyQualifiedScopeName: string
        screenerStorageAccountConnectionString: string
      }
      contentApi: {
        databaseUserPassword: string
      }
      dataApi: {
        databaseUserPassword: string
      }
      importer: {
        databaseUserPassword: string
      }
      notifier: {
        databaseUserPassword: string
        govUkNotifyApiKey: string
        tokenSecretKey: string
      }
      publicApi: {
        apiAppRegistrationClientId: string
        dataProcessorAppRegistrationClientId: string
        appGatewayFauapiHeaders: string
      }
      publicSite: {
        basicAuthUsername: string
        basicAuthPassword: string
      }
      publisher: {
        databaseUserPassword: string
        notifyApiKey: string
      }
      screener: {
        appRegistrationClientId: string
      }
      bauEmail: string
      coreStorageAccountConnectionString: string
      importerStorageAccountConnectionString: string
      notifierStorageAccountConnectionString: string
      publicStorageAccountConnectionString: string
      publisherStorageAccountConnectionString: string
      analyticsStorageAccountConnectionString: string
      nlSearchStorageAccountConnectionString: string
      searchDocsStorageAccountConnectionString: string
      searchStorageAccountConnectionString: string
    }
  }
  alertsGroup: string
  alertsLogicApp: string
  databases: {
    coreSqlServer: string
    publicSqlServer: string
    contentDb: string
    statisticsDb: string
    postgreSqlFlexibleServer: string
  }
  eventGrid: {
    topics: {
      publicationChanged: string
      releaseChanged: string
      releaseVersionChanged: string
      themeChanged: string
    }
    systemTopics: {
      @description('Key Vault\'s system topic, which turns certificate expiry events into alerts.')
      keyVault: string
    }
  }
  logAnalyticsWorkspace: string
}

// TODO EES-7502 - use standardised naming convention for Core and Notifier storage, which use
// "storage" rather than "sa" in Test and Pre-Production.
@export()
func getResourceNamesForEnvironment(context ResourceNamingContext) ResourceNames => (context.?elz ?? false)
  ? getElzResourceNames(context.environmentIdentifier)
  : getResourceNames(
      context.environmentIdentifier,
      '${context.environmentIdentifier}-ees-papi',
      '${context.environmentIdentifier}-ees-sapi',
      '${context.environmentIdentifier}-ees',
      (context.environmentName == 'Test' || context.environmentName == 'Pre-Production') ? 'storage' : abbreviations.storageStorageAccounts
    )

func getResourceNames(
  legacyResourcePrefix string,
  publicApiResourcePrefix string,
  screenerResourcePrefix string,
  newResourcePrefix string,
  legacyStorageAccountAbbreviation string) ResourceNames => {

    acr: {
      serverName: 'eesacr'
    }
    admin: {
    identity: '${legacyResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-ees-admin'
    appService: '${legacyResourcePrefix}-${abbreviations.webSitesAppService}-ees-admin'
    appServicePlan: '${legacyResourcePrefix}-${abbreviations.webServerFarms}-ees-admin'
    appInsights: '${legacyResourcePrefix}-${abbreviations.insightsComponents}-ees-admin'
    signalRName: '${legacyResourcePrefix}-${abbreviations.signalRServiceSignalR}-ees-admin'
  }
  analytics: {
    identity: '${newResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-analytics'
    functionApp: '${newResourcePrefix}-${abbreviations.webSitesFunctions}-analytics'
    appServicePlan: '${newResourcePrefix}-${abbreviations.webServerFarms}-analytics'
    appInsights: '${newResourcePrefix}-${abbreviations.insightsComponents}-analytics'
    functionStorageAccount: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}anlytfa'
    storage: {
      storageAccountName: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}anlyt'
      fileShareName: '${newResourcePrefix}-${abbreviations.fileShare}-anlyt'
    }
  }
  applicationGateway: {
    applicationGateway: '${newResourcePrefix}-${abbreviations.networkApplicationGateways}-01'
    managedIdentity: '${newResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-${abbreviations.networkApplicationGateways}-01'
    publicIpAddress: '${publicApiResourcePrefix}-pip'
    frontendIpConfig: '${publicApiResourcePrefix}-public-frontend-ip-config'
    globalWafPolicy: '${newResourcePrefix}-${abbreviations.networkApplicationGateways}-01-global-afwp'
    sites: {
      publicSite: {
        backend: '${legacyResourcePrefix}-${abbreviations.webSitesAppService}-ees-public-site-backend'
        route: '${legacyResourcePrefix}-${abbreviations.webSitesAppService}-ees-public-site-route'
        site: '${legacyResourcePrefix}-${abbreviations.webSitesAppService}-ees-public-site-site'
      }
      publicApi: {
        backend: '${publicApiResourcePrefix}-${abbreviations.appContainerApps}-api'
        route: publicApiResourcePrefix
        site: publicApiResourcePrefix
        wafPolicy: '${newResourcePrefix}-${abbreviations.networkApplicationGateways}-01-public-api-afwp'
        rewriteSet: '${publicApiResourcePrefix}-docs-rewrites'
      }
      publicApiDocs: {
        backend: '${publicApiResourcePrefix}-${abbreviations.staticWebApps}-docs'
        pathRules: {
          backend: 'docs-backend'
          rootRedirect: 'docs-root-redirect'
        }
      }
    }
  }
  backups: {
    backupVault: '${newResourcePrefix}-${abbreviations.backupVaults}'
    backupVaultBlobsPolicy: '${newResourcePrefix}-blob-${abbreviations.backupVaultPolicies}'
    backupVaultPsqlFlexibleServerPolicy: '${newResourcePrefix}-psql-flexible-server-${abbreviations.backupVaultPolicies}'
    recoveryServicesVault: '${newResourcePrefix}-${abbreviations.recoveryServicesVaults}'
  }
  containerAppEnvironment: '${newResourcePrefix}-${abbreviations.appManagedEnvironments}-01'
  contentApi: {
    identity: '${legacyResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-ees-content'
    appService: '${legacyResourcePrefix}-${abbreviations.webSitesAppService}-ees-content'
    appServicePlan: '${legacyResourcePrefix}-${abbreviations.webServerFarms}-ees-content'
    appInsights: '${legacyResourcePrefix}-${abbreviations.insightsComponents}-ees-content'
  }
  dataApi: {
    identity: '${legacyResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-ees-data'
    appService: '${legacyResourcePrefix}-${abbreviations.webSitesAppService}-ees-data'
    appServicePlan: '${legacyResourcePrefix}-${abbreviations.webServerFarms}-ees-data'
    appInsights: '${legacyResourcePrefix}-${abbreviations.insightsComponents}-ees-data'
  }
  dataFactory: '${legacyResourcePrefix}-${abbreviations.dataFactoryFactories}-ees-release'
  frontDoor: {
    frontDoorName: '${newResourcePrefix}-${abbreviations.frontDoorProfiles}'
    defaultEndpoint: {
      endpointName: '${newResourcePrefix}-${abbreviations.frontDoorEndpoints}'
    }
    wafPolicy: '${replace(newResourcePrefix, '-', '')}${abbreviations.frontDoorProfiles}${abbreviations.frontDoorWafPolicies}'
    wafSecurityPolicy: '${replace(newResourcePrefix, '-', '')}${abbreviations.frontDoorProfiles}${abbreviations.frontDoorWafSecurityPolicies}'
    // TODO EES-7502 - the public site's origin group, origin and route were the first Front Door
    // resources added and have generic names, whereas later ones (e.g. the Content API's) name their
    // purpose. Name these after the public site under the ELZ naming convention.
    publicSite: {
      customDomain: '${newResourcePrefix}-public-site-${abbreviations.frontDoorDomains}'
      originGroup: '${newResourcePrefix}-${abbreviations.frontDoorOriginGroups}'
      origin: '${newResourcePrefix}-${abbreviations.frontDoorOrigins}'
      route: '${newResourcePrefix}-${abbreviations.frontDoorRoutes}'
    }
    contentApi: {
      customDomain: '${newResourcePrefix}-content-${abbreviations.frontDoorDomains}'
      originGroup: '${newResourcePrefix}-content-${abbreviations.frontDoorOriginGroups}'
      origin: '${newResourcePrefix}-content-${abbreviations.frontDoorOrigins}'
      route: '${newResourcePrefix}-content-${abbreviations.frontDoorRoutes}'
      allFilesCacheRoute: '${newResourcePrefix}-content-all-files-cache-${abbreviations.frontDoorRoutes}'
    }
  }
  importer: {
    identity: '${legacyResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-ees-importer'
    functionApp: '${legacyResourcePrefix}-${abbreviations.webSitesFunctions}-ees-importer'
    appServicePlan: '${legacyResourcePrefix}-${abbreviations.webServerFarms}-ees-importer'
    appInsights: '${legacyResourcePrefix}-${abbreviations.insightsComponents}-ees-importer'
    storageAccount: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}importer'
  }
  nlSearch: {
    identity: '${newResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-nlsearch'
    functionApp: '${newResourcePrefix}-${abbreviations.webSitesFunctions}-nlsearch'
    appServicePlan: '${newResourcePrefix}-${abbreviations.webServerFarms}-nlsearch'
    functionStorageAccount: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}nlsearchfn'
  }
  notifier: {
    identity: '${legacyResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-ees-notify'
    functionApp: '${legacyResourcePrefix}-${abbreviations.webSitesFunctions}-ees-notify'
    appServicePlan: '${legacyResourcePrefix}-${abbreviations.webServerFarms}-ees-notify'
    appInsights: '${legacyResourcePrefix}-${abbreviations.insightsComponents}-ees-notify'
    storageAccount: '${legacyResourcePrefix}${legacyStorageAccountAbbreviation}eesnotify'
  }
  publicApi: {
    apiApp: '${publicApiResourcePrefix}-${abbreviations.appContainerApps}-api'
    apiAppIdentity: '${publicApiResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-${abbreviations.appContainerApps}-api'
    appInsights: '${publicApiResourcePrefix}-${abbreviations.insightsComponents}'
    docsApp: '${publicApiResourcePrefix}-${abbreviations.staticWebApps}-docs'
    processor: {
      functionApp: '${publicApiResourcePrefix}-${abbreviations.webSitesFunctions}-processor'
      // TODO EES-7502 - the Data Processor's App Service Plan was given the same name as the Function App
      // itself, rather than a name using the App Service Plan abbreviation.
      appServicePlan: '${publicApiResourcePrefix}-${abbreviations.webSitesFunctions}-processor'
      identity: '${publicApiResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-${abbreviations.webSitesFunctions}-processor'
      storageAccountsPrefix: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}processor'
    }
    storage: {
      storageAccount: '${replace(publicApiResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}'
      fileShare: '${publicApiResourcePrefix}-share-data'
    }
  }
  publicSite: {
    identity: '${legacyResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-ees-public-site'
    appService: '${legacyResourcePrefix}-${abbreviations.webSitesAppService}-ees-public-site'
    appServicePlan: '${legacyResourcePrefix}-${abbreviations.webServerFarms}-ees-public-site'
    appInsights: '${legacyResourcePrefix}-${abbreviations.insightsComponents}-ees-public-site'
  }
  publisher: {
    identity: '${legacyResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-ees-publisher'
    functionApp: '${legacyResourcePrefix}-${abbreviations.webSitesFunctions}-ees-publisher'
    appServicePlan: '${legacyResourcePrefix}-${abbreviations.webServerFarms}-ees-publisher'
    appInsights: '${legacyResourcePrefix}-${abbreviations.insightsComponents}-ees-publisher'
    storageAccount: '${legacyResourcePrefix}${abbreviations.storageStorageAccounts}eespublisher'
  }
  screener: {
    identity: '${screenerResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-screener'
    functionApp: '${screenerResourcePrefix}-${abbreviations.webSitesFunctions}-screener'
    // TODO EES-7502 - the Screener's App Service Plan was given the same name as the Function App itself,
    // rather than a name using the App Service Plan abbreviation.
    appServicePlan: '${screenerResourcePrefix}-${abbreviations.webSitesFunctions}-screener'
    appInsights: '${screenerResourcePrefix}-${abbreviations.insightsComponents}-screener'
    functionStorageAccount: '${replace(screenerResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}fn'
    logsStorageAccount: '${replace(screenerResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}logs'
    logsFileShare: '${screenerResourcePrefix}-${abbreviations.webSitesFunctions}-screener-logs-${abbreviations.fileShare}'
  }
  search: {
    service: '${newResourcePrefix}-${abbreviations.searchSearchServices}'
    storageAccount: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}search'
    appInsights: '${newResourcePrefix}-${abbreviations.insightsComponents}-search'
  }
  searchDocs: {
    identity: '${newResourcePrefix}-${abbreviations.managedIdentityUserAssignedIdentities}-searchdocs'
    functionApp: '${newResourcePrefix}-${abbreviations.webSitesFunctions}-searchdocs'
    appServicePlan: '${newResourcePrefix}-${abbreviations.webServerFarms}-searchdocs'
    functionStorageAccount: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}searchdocsfn'
    eventSubscriptions: {
      publicationArchived: '${newResourcePrefix}-${abbreviations.eventGridSubscriptions}-publication-archived'
      publicationChanged: '${newResourcePrefix}-${abbreviations.eventGridSubscriptions}-publication-changed'
      publicationDeleted: '${newResourcePrefix}-${abbreviations.eventGridSubscriptions}-publication-deleted'
      publicationLatestPublishedReleaseReordered: '${newResourcePrefix}-${abbreviations.eventGridSubscriptions}-publication-latest-published-release-reordered'
      publicationRestored: '${newResourcePrefix}-${abbreviations.eventGridSubscriptions}-publication-restored'
      releaseSlugChanged: '${newResourcePrefix}-${abbreviations.eventGridSubscriptions}-release-slug-changed'
      releaseVersionPublished: '${newResourcePrefix}-${abbreviations.eventGridSubscriptions}-release-version-published'
      themeChanged: '${newResourcePrefix}-${abbreviations.eventGridSubscriptions}-theme-changed'
    }
  }
  storageAccounts: {
    core: '${legacyResourcePrefix}${legacyStorageAccountAbbreviation}eescore'
    public: '${legacyResourcePrefix}${abbreviations.storageStorageAccounts}eespublic'
    logging: '${legacyResourcePrefix}${abbreviations.storageStorageAccounts}eeslogging'
  }
  // TODO EES-7502 - we have a number of different naming conventions for subnets.
  vnet: {
    vnet: '${legacyResourcePrefix}-vnet-ees'
    resourceGroup: '${legacyResourcePrefix}-${abbreviations.resourcesResourceGroups}-ees'
    subnets: {
      // Core shared infrastructure subnets.
      applicationGateway: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-agw-01'
      eventGridCustomTopicPrivateEndpoints: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-evgt-pep'

      // Core application subnets.
      admin: '${legacyResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-ees-admin'
      contentApi: '${legacyResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-ees-content'
      dataApi: '${legacyResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-ees-data'
      importer: '${legacyResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-ees-importer'
      notifier: '${legacyResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-ees-notify'
      publisher: '${legacyResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-ees-publisher'
      sqlServerPrivateEndpoints: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-sqlsvr-pep'
      publicSitePrivateEndpoints: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-publicsite-pep'

      // Screener subnets.
      screenerFunctionApp: '${screenerResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-fa-screener'
      screenerStoragePrivateEndpoints: '${screenerResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-sa-screener-pep'

      // Public API subnets.
      publicApiDataProcessor: '${publicApiResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-fa-processor'
      publicApiDataProcessorPrivateEndpoints: '${publicApiResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-fa-processor-pep'
      publicApiStoragePrivateEndpoints: '${publicApiResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-sa-pep'
      containerAppEnvironment: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-cae-01'
      psqlFlexibleServer: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-psql-flexibleserver'

      // NL Search subnets.
      nlSearchFunctionApp: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-fa-nlsearch'
      nlSearchFunctionAppPrivateEndpoints: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-fa-nlsearch-pep'

      // Search subnets.
      searchDocsFunctionApp: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-fa-searchdocs'
      searchDocsFunctionAppPrivateEndpoints: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-fa-searchdocs-pep'
      searchStoragePrivateEndpoints: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-sa-search-pep'

      // Analytics subnets.
      analyticsFunctionApp: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-fa-analytics'
      analyticsStoragePrivateEndpoints: '${newResourcePrefix}-${abbreviations.networkVirtualNetworksSubnets}-sa-anlyt-pep'
    }
  }
  keyVault: {
    keyVault: '${legacyResourcePrefix}-kv-ees-01'
    keys: {
      dataProtection: 'ees-dataprotection-key'
    }
    certificates: {
      publicSite: '${legacyResourcePrefix}-${abbreviations.webSitesAppService}-ees-public-site-certificate'
      contentApiFrontDoor: '${legacyResourcePrefix}-${abbreviations.webSitesAppService}-ees-content-afd-certificate'
      publicApiAppGateway: '${publicApiResourcePrefix}-certificate'
    }
    secrets: {
      acr: {
        dockerPullUsername: 'DOCKER-REGISTRY-SERVER-USERNAME'
        dockerPullPassword: 'DOCKER-REGISTRY-SERVER-PASSWORD'
        dockerRegistryServerDomain: 'DOCKER-REGISTRY-SERVER-DOMAIN'
      }
      admin: {
        adminGovUkNotifyApiKey: 'ees-admin-govuknotify-api-key'
        adminSignalrConnectionString: 'ees-signalr-admin-connectionstring'
        databaseUserPassword: 'ees-sql-password-admin'
        openIdConnectClientId: 'ees-openidconnect-clientid'
        openIdConnectAuthority: 'ees-openidconnect-authority'
        openIdConnectValidAudience: 'ees-openidconnect-valid-audience'
        openIdConnectValidIssuers: 'ees-openidconnect-valid-issuers'
        openIdConnectFullyQualifiedScopeName: 'ees-openidconnect-fully-qualified-scope-name'
        screenerStorageAccountConnectionString: '${legacyResourcePrefix}eessapisafn-connection-string'
      }
      contentApi: {
        databaseUserPassword: 'ees-sql-public-password-content'
      }
      dataApi: {
        databaseUserPassword: 'ees-sql-public-password-data'
      }
      importer: {
        databaseUserPassword: 'ees-sql-password-importer'
      }
      notifier: {
        databaseUserPassword: 'ees-sql-password-notifier'
        govUkNotifyApiKey: 'ees-notifier-govuknotify-api-key'
        tokenSecretKey: 'ees-notifier-token-secret-key'
      }
      publicApi: {
        apiAppRegistrationClientId: 'ees-public-api-app-registration-client-id'
        dataProcessorAppRegistrationClientId: 'ees-public-api-data-processor-app-registration-client-id'
        appGatewayFauapiHeaders: 'ees-publicapi-app-gateway-fauapi-headers'
      }
      publicSite: {
        basicAuthUsername: 'ees-public-site-basic-auth-username'
        basicAuthPassword: 'ees-public-site-basic-auth-password'
      }
      publisher: {
        databaseUserPassword: 'ees-sql-password-publisher'
        notifyApiKey: 'ees-publisher-govuknotify-api-key'
      }
      screener: {
        appRegistrationClientId: 'ees-screener-app-registration-client-id'
      }
      bauEmail: 'ees-bau-email'
      coreStorageAccountConnectionString: 'ees-storage-core'
      importerStorageAccountConnectionString: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}importer-connection-string'
      notifierStorageAccountConnectionString: '${legacyResourcePrefix}${legacyStorageAccountAbbreviation}eesnotify-connection-string'
      publicStorageAccountConnectionString: 'ees-storage-public'
      publisherStorageAccountConnectionString: '${legacyResourcePrefix}${abbreviations.storageStorageAccounts}eespublisher-connection-string'
      analyticsStorageAccountConnectionString: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}anlytfa-connection-string'
      nlSearchStorageAccountConnectionString: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}nlsearchfn-connection-string'
      searchDocsStorageAccountConnectionString: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}searchdocsfn-connection-string'
      searchStorageAccountConnectionString: '${replace(newResourcePrefix, '-', '')}${abbreviations.storageStorageAccounts}search-connection-string'
    }
  } 
  alertsGroup: '${legacyResourcePrefix}-ag-ees-alertedusers'
  alertsLogicApp: '${legacyResourcePrefix}-${abbreviations.logicWorkflows}-ees-slackwebhook'
    databases: {
    coreSqlServer: '${legacyResourcePrefix}-sqlsvr-ees-01'
    publicSqlServer: '${legacyResourcePrefix}-sqlsvr-ees-02'
    contentDb: 'content'
    statisticsDb: 'statistics'
    postgreSqlFlexibleServer: '${newResourcePrefix}-${abbreviations.dBforPostgreSQLServers}'
  }
  eventGrid: {
    topics: {
      publicationChanged: '${newResourcePrefix}-${abbreviations.eventGridTopics}-${eventTopics.publicationChanged}'
      releaseChanged: '${newResourcePrefix}-${abbreviations.eventGridTopics}-${eventTopics.releaseChanged}'
      releaseVersionChanged: '${newResourcePrefix}-${abbreviations.eventGridTopics}-${eventTopics.releaseVersionChanged}'
      themeChanged: '${newResourcePrefix}-${abbreviations.eventGridTopics}-${eventTopics.themeChanged}'
    }
    systemTopics: {
      keyVault: '${newResourcePrefix}-${abbreviations.eventGridSystemTopics}-keyvault'
    }
  }
  logAnalyticsWorkspace: '${newResourcePrefix}-${abbreviations.operationalInsightsWorkspaces}'
}

// Builds a resource name using the ELZ naming convention "{environment}{type}-uks-{workload}01"
// e.g. s292d01app-uks-dataapi01.
func elzName(environmentIdentifier string, abbreviation string, workload string) string =>
  '${environmentIdentifier}${abbreviation}-uks-${workload}01'

// Builds a resource name using the ELZ naming convention but without the "01" instance number, for resources that
// are named by their purpose and would never have a second instance for the same purpose, but whose names still need
// to be unique beyond their resource group e.g. Event Grid topics, whose endpoints are unique per region.
func elzPurposeName(environmentIdentifier string, abbreviation string, purpose string) string =>
  '${environmentIdentifier}${abbreviation}-uks-${purpose}'

// Builds a resource name using the ELZ naming convention but without the environment prefix or "01" instance
// number, for policies and child resources whose names only need to be unique within their parent or resource group
// e.g. subnets, file shares, WAF policies and Front Door routes.
func elzLocalName(abbreviation string, purpose string) string =>
  '${abbreviation}-uks-${purpose}'

// Storage Account names may only contain lowercase letters and numbers, up to 24 characters, so these drop the
// hyphens and the trailing "01" from the ELZ naming convention e.g. s292d01stukscore.
func elzStorageAccountName(environmentIdentifier string, workload string) string =>
  '${environmentIdentifier}${elzAbbreviations.storageStorageAccounts}uks${workload}'

// The one subnet shared by every private endpoint in an ELZ environment.
var elzPrivateEndpointsSubnetName = elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'pep')

func getElzResourceNames(env string) ResourceNames => {
  acr: {
    serverName: '${env}${elzAbbreviations.containerRegistryRegistries}uksees01'
  }
  admin: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'admin')
    appService: elzName(env, elzAbbreviations.webSitesAppService, 'admin')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'admin')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'admin')
    signalRName: elzName(env, elzAbbreviations.signalRServiceSignalR, 'admin')
  }
  analytics: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'analytics')
    functionApp: elzName(env, elzAbbreviations.webSitesFunctions, 'analytics')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'analytics')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'analytics')
    functionStorageAccount: elzStorageAccountName(env, 'analyticsfn')
    storage: {
      storageAccountName: elzStorageAccountName(env, 'analytics')
      fileShareName: elzLocalName(elzAbbreviations.fileShare, 'analytics')
    }
  }
  applicationGateway: {
    applicationGateway: elzName(env, elzAbbreviations.networkApplicationGateways, 'ees')
    managedIdentity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'agw')
    publicIpAddress: elzName(env, elzAbbreviations.networkPublicIPAddresses, 'agw')
    frontendIpConfig: 'public-frontend-ip-config'
    globalWafPolicy: elzLocalName(elzAbbreviations.networkFirewallPoliciesWebApplication, 'agwglobal')
    sites: {
      publicSite: {
        backend: 'publicsite-backend'
        route: 'publicsite-routing-rule'
        site: 'publicsite-site'
      }
      publicApi: {
        backend: 'papi-backend'
        route: 'papi-routing-rule'
        site: 'papi-site'
        wafPolicy: elzLocalName(elzAbbreviations.networkFirewallPoliciesWebApplication, 'agwpapi')
        rewriteSet: 'papidocs-rewrites'
      }
      publicApiDocs: {
        backend: 'papidocs-backend'
        // Path rules on the Public API's route. "papidocs-backend" is already the backend pool's name.
        pathRules: {
          backend: 'papidocs-path-rule'
          rootRedirect: 'papidocs-root-redirect-rule'
        }
      }
    }
  }
  backups: {
    backupVault: elzName(env, elzAbbreviations.backupVaults, 'ees')
    backupVaultBlobsPolicy: elzLocalName(elzAbbreviations.backupVaultPolicies, 'blob')
    backupVaultPsqlFlexibleServerPolicy: elzLocalName(elzAbbreviations.backupVaultPolicies, 'psql')
    recoveryServicesVault: elzName(env, elzAbbreviations.recoveryServicesVaults, 'ees')
  }
  containerAppEnvironment: elzName(env, elzAbbreviations.appManagedEnvironments, 'ees')
  contentApi: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'contentapi')
    appService: elzName(env, elzAbbreviations.webSitesAppService, 'contentapi')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'contentapi')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'contentapi')
  }
  dataApi: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'dataapi')
    appService: elzName(env, elzAbbreviations.webSitesAppService, 'dataapi')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'dataapi')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'dataapi')
  }
  dataFactory: elzName(env, elzAbbreviations.dataFactoryFactories, 'ees')
  frontDoor: {
    frontDoorName: elzName(env, elzAbbreviations.frontDoorProfiles, 'ees')
    defaultEndpoint: {
      endpointName: elzName(env, elzAbbreviations.frontDoorEndpoints, 'ees')
    }
    // Front Door WAF policy names may only contain letters and numbers.
    wafPolicy: '${elzAbbreviations.frontDoorWafPolicies}uksees'
    wafSecurityPolicy: elzLocalName(elzAbbreviations.frontDoorWafSecurityPolicies, 'ees')
    publicSite: {
      customDomain: elzLocalName(elzAbbreviations.frontDoorDomains, 'publicsite')
      originGroup: elzLocalName(elzAbbreviations.frontDoorOriginGroups, 'publicsite')
      origin: elzLocalName(elzAbbreviations.frontDoorOrigins, 'publicsite')
      route: elzLocalName(elzAbbreviations.frontDoorRoutes, 'publicsite')
    }
    contentApi: {
      customDomain: elzLocalName(elzAbbreviations.frontDoorDomains, 'contentapi')
      originGroup: elzLocalName(elzAbbreviations.frontDoorOriginGroups, 'contentapi')
      origin: elzLocalName(elzAbbreviations.frontDoorOrigins, 'contentapi')
      route: elzLocalName(elzAbbreviations.frontDoorRoutes, 'contentapi')
      allFilesCacheRoute: elzLocalName(elzAbbreviations.frontDoorRoutes, 'contentapiallfilescache')
    }
  }
  importer: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'importer')
    functionApp: elzName(env, elzAbbreviations.webSitesFunctions, 'importer')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'importer')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'importer')
    storageAccount: elzStorageAccountName(env, 'importer')
  }
  nlSearch: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'nlsearch')
    functionApp: elzName(env, elzAbbreviations.webSitesFunctions, 'nlsearch')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'nlsearch')
    functionStorageAccount: elzStorageAccountName(env, 'nlsearchfn')
  }
  notifier: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'notifier')
    functionApp: elzName(env, elzAbbreviations.webSitesFunctions, 'notifier')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'notifier')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'notifier')
    storageAccount: elzStorageAccountName(env, 'notifier')
  }
  publicApi: {
    apiApp: elzName(env, elzAbbreviations.appContainerApps, 'papiapi')
    apiAppIdentity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'papiapi')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'papi')
    docsApp: elzName(env, elzAbbreviations.staticWebApps, 'papidocs')
    processor: {
      functionApp: elzName(env, elzAbbreviations.webSitesFunctions, 'papiprocessor')
      appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'papiprocessor')
      identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'papiprocessor')
      // Suffixed with "mg", "s1" and "s2". "papiprocessor" would take the longest of these over the
      // 24 character limit for Storage Account names.
      storageAccountsPrefix: elzStorageAccountName(env, 'papiproc')
    }
    storage: {
      storageAccount: elzStorageAccountName(env, 'papi')
      fileShare: elzLocalName(elzAbbreviations.fileShare, 'papidata')
    }
  }
  publicSite: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'publicsite')
    appService: elzName(env, elzAbbreviations.webSitesAppService, 'publicsite')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'publicsite')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'publicsite')
  }
  publisher: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'publisher')
    functionApp: elzName(env, elzAbbreviations.webSitesFunctions, 'publisher')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'publisher')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'publisher')
    storageAccount: elzStorageAccountName(env, 'publisher')
  }
  screener: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'screener')
    functionApp: elzName(env, elzAbbreviations.webSitesFunctions, 'screener')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'screener')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'screener')
    functionStorageAccount: elzStorageAccountName(env, 'screenerfn')
    logsStorageAccount: elzStorageAccountName(env, 'screenerlogs')
    logsFileShare: elzLocalName(elzAbbreviations.fileShare, 'screenerlogs')
  }
  search: {
    service: elzName(env, elzAbbreviations.searchSearchServices, 'ees')
    storageAccount: elzStorageAccountName(env, 'search')
    appInsights: elzName(env, elzAbbreviations.insightsComponents, 'search')
  }
  searchDocs: {
    identity: elzName(env, elzAbbreviations.managedIdentityUserAssignedIdentities, 'searchdocs')
    functionApp: elzName(env, elzAbbreviations.webSitesFunctions, 'searchdocs')
    appServicePlan: elzName(env, elzAbbreviations.webServerFarms, 'searchdocs')
    functionStorageAccount: elzStorageAccountName(env, 'searchdocsfn')
    eventSubscriptions: {
      publicationArchived: elzLocalName(elzAbbreviations.eventGridSubscriptions, 'publicationarchived')
      publicationChanged: elzLocalName(elzAbbreviations.eventGridSubscriptions, 'publicationchanged')
      publicationDeleted: elzLocalName(elzAbbreviations.eventGridSubscriptions, 'publicationdeleted')
      publicationLatestPublishedReleaseReordered: elzLocalName(elzAbbreviations.eventGridSubscriptions, 'publicationlatestpublishedreleasereordered')
      publicationRestored: elzLocalName(elzAbbreviations.eventGridSubscriptions, 'publicationrestored')
      releaseSlugChanged: elzLocalName(elzAbbreviations.eventGridSubscriptions, 'releaseslugchanged')
      releaseVersionPublished: elzLocalName(elzAbbreviations.eventGridSubscriptions, 'releaseversionpublished')
      themeChanged: elzLocalName(elzAbbreviations.eventGridSubscriptions, 'themechanged')
    }
  }
  storageAccounts: {
    core: elzStorageAccountName(env, 'core')
    public: elzStorageAccountName(env, 'public')
    logging: elzStorageAccountName(env, 'logging')
  }
  // See core/application/virtual-network/README.md for the layout. Every private endpoint role uses the one shared
  // private endpoint subnet.
  vnet: {
    // TODO EES-7425 - placeholder until the platform team, who create the VNet, give us its name.
    vnet: elzName(env, elzAbbreviations.networkVirtualNetworks, 'ees')

    // The platform team's "core" resource group, which holds the VNet.
    resourceGroup: elzPurposeName(env, elzAbbreviations.resourcesResourceGroups, 'core')
    subnets: {
      // Core shared infrastructure subnets.
      applicationGateway: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'agw')
      eventGridCustomTopicPrivateEndpoints: elzPrivateEndpointsSubnetName

      // Core application subnets.
      admin: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'admin')
      contentApi: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'contentapi')
      dataApi: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'dataapi')
      importer: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'importer')
      notifier: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'notifier')
      publisher: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'publisher')
      sqlServerPrivateEndpoints: elzPrivateEndpointsSubnetName
      publicSitePrivateEndpoints: elzPrivateEndpointsSubnetName
      privateEndpoints: elzPrivateEndpointsSubnetName
      publicSite: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'publicsite')

      // Screener subnets.
      screenerFunctionApp: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'screener')
      screenerStoragePrivateEndpoints: elzPrivateEndpointsSubnetName

      // Public API subnets.
      publicApiDataProcessor: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'papiprocessor')
      publicApiDataProcessorPrivateEndpoints: elzPrivateEndpointsSubnetName
      publicApiStoragePrivateEndpoints: elzPrivateEndpointsSubnetName
      containerAppEnvironment: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'cae')
      psqlFlexibleServer: elzPrivateEndpointsSubnetName

      // NL Search subnets.
      nlSearchFunctionApp: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'nlsearch')
      nlSearchFunctionAppPrivateEndpoints: elzPrivateEndpointsSubnetName

      // Search subnets.
      searchDocsFunctionApp: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'searchdocs')
      searchDocsFunctionAppPrivateEndpoints: elzPrivateEndpointsSubnetName
      searchStoragePrivateEndpoints: elzPrivateEndpointsSubnetName

      // Analytics subnets.
      analyticsFunctionApp: elzLocalName(elzAbbreviations.networkVirtualNetworksSubnets, 'analytics')
      analyticsStoragePrivateEndpoints: elzPrivateEndpointsSubnetName
    }

    // Each NSG is named after its subnet.
    networkSecurityGroups: {
      applicationGateway: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'agw')
      admin: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'admin')
      contentApi: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'contentapi')
      dataApi: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'dataapi')
      importer: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'importer')
      notifier: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'notifier')
      publisher: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'publisher')
      privateEndpoints: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'pep')
      publicSite: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'publicsite')
      screenerFunctionApp: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'screener')
      publicApiDataProcessor: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'papiprocessor')
      containerAppEnvironment: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'cae')
      nlSearchFunctionApp: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'nlsearch')
      searchDocsFunctionApp: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'searchdocs')
      analyticsFunctionApp: elzPurposeName(env, elzAbbreviations.networkNetworkSecurityGroups, 'analytics')
    }
  }
  keyVault: {
    keyVault: elzName(env, elzAbbreviations.keyVaultVaults, 'ees')
    keys: {
      // Shared by the App Services (Admin, Content API, Data API) for their ASP.NET Core Data Protection key ring.
      dataProtection: 'app-service-dataprotection-key'
    }
    // Certificates and secrets live in a Key Vault dedicated to EES in a single environment, so their names
    // need neither an "ees-" prefix nor an environment prefix. They are named "{workload}-{purpose}", using the
    // same workload names as the resources above e.g. "publicsite-basic-auth-username".
    certificates: {
      publicSite: 'publicsite-certificate'
      contentApiFrontDoor: 'contentapi-afd-certificate'
      publicApiAppGateway: 'papi-agw-certificate'
    }
    secrets: {
      acr: {
        dockerPullUsername: 'DOCKER-REGISTRY-SERVER-USERNAME'
        dockerPullPassword: 'DOCKER-REGISTRY-SERVER-PASSWORD'
        dockerRegistryServerDomain: 'DOCKER-REGISTRY-SERVER-DOMAIN'
      }
      admin: {
        adminGovUkNotifyApiKey: 'admin-govuknotify-api-key'
        adminSignalrConnectionString: 'admin-signalr-connection-string'
        databaseUserPassword: 'admin-sql-password'
        openIdConnectClientId: 'admin-openidconnect-client-id'
        openIdConnectAuthority: 'admin-openidconnect-authority'
        openIdConnectValidAudience: 'admin-openidconnect-valid-audience'
        openIdConnectValidIssuers: 'admin-openidconnect-valid-issuers'
        openIdConnectFullyQualifiedScopeName: 'admin-openidconnect-fully-qualified-scope-name'
        screenerStorageAccountConnectionString: 'screener-storage-connection-string'
      }
      contentApi: {
        databaseUserPassword: 'contentapi-sql-password'
      }
      dataApi: {
        databaseUserPassword: 'dataapi-sql-password'
      }
      importer: {
        databaseUserPassword: 'importer-sql-password'
      }
      notifier: {
        databaseUserPassword: 'notifier-sql-password'
        govUkNotifyApiKey: 'notifier-govuknotify-api-key'
        tokenSecretKey: 'notifier-token-secret-key'
      }
      publicApi: {
        apiAppRegistrationClientId: 'papi-app-registration-client-id'
        dataProcessorAppRegistrationClientId: 'papiprocessor-app-registration-client-id'
        appGatewayFauapiHeaders: 'papi-agw-fauapi-headers'
      }
      publicSite: {
        basicAuthUsername: 'publicsite-basic-auth-username'
        basicAuthPassword: 'publicsite-basic-auth-password'
      }
      publisher: {
        databaseUserPassword: 'publisher-sql-password'
        notifyApiKey: 'publisher-govuknotify-api-key'
      }
      screener: {
        appRegistrationClientId: 'screener-app-registration-client-id'
      }
      bauEmail: 'bau-email'
      coreStorageAccountConnectionString: 'core-storage-connection-string'
      importerStorageAccountConnectionString: 'importer-storage-connection-string'
      notifierStorageAccountConnectionString: 'notifier-storage-connection-string'
      publicStorageAccountConnectionString: 'public-storage-connection-string'
      publisherStorageAccountConnectionString: 'publisher-storage-connection-string'
      analyticsStorageAccountConnectionString: 'analytics-storage-connection-string'
      nlSearchStorageAccountConnectionString: 'nlsearch-storage-connection-string'
      searchDocsStorageAccountConnectionString: 'searchdocs-storage-connection-string'
      searchStorageAccountConnectionString: 'search-storage-connection-string'
    }
  }
  alertsGroup: elzName(env, elzAbbreviations.insightsActionGroups, 'alertedusers')
  alertsLogicApp: elzName(env, elzAbbreviations.logicWorkflows, 'alerts')
  databases: {
    coreSqlServer: elzName(env, elzAbbreviations.sqlServers, 'core')
    publicSqlServer: elzName(env, elzAbbreviations.sqlServers, 'public')
    contentDb: 'content'
    statisticsDb: 'statistics'
    postgreSqlFlexibleServer: elzName(env, elzAbbreviations.dBforPostgreSQLServers, 'ees')
  }
  eventGrid: {
    topics: {
      publicationChanged: elzPurposeName(env, elzAbbreviations.eventGridTopics, replace(eventTopics.publicationChanged, '-', ''))
      releaseChanged: elzPurposeName(env, elzAbbreviations.eventGridTopics, replace(eventTopics.releaseChanged, '-', ''))
      releaseVersionChanged: elzPurposeName(env, elzAbbreviations.eventGridTopics, replace(eventTopics.releaseVersionChanged, '-', ''))
      themeChanged: elzPurposeName(env, elzAbbreviations.eventGridTopics, replace(eventTopics.themeChanged, '-', ''))
    }
    systemTopics: {
      keyVault: elzPurposeName(env, elzAbbreviations.eventGridSystemTopics, 'keyvault')
    }
  }
  logAnalyticsWorkspace: elzName(env, elzAbbreviations.operationalInsightsWorkspaces, 'ees')
}

