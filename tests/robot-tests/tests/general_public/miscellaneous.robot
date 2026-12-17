*** Settings ***
Resource            ../libs/public-common.robot

Suite Setup         user opens the browser
Suite Teardown      user closes the browser
Test Setup          fail test fast if required

Force Tags          GeneralPublic    Local    Dev    Test    Preprod    Prod


*** Test Cases ***
Verify public page loads
    user navigates to public site homepage
    user waits until page contains    Explore education statistics

Verify can accept cookie banner
    user waits until page contains    We use some essential cookies to make this service work.

    cookie should not exist    ees_banner_seen
    cookie should not exist    ees_disable_google_analytics

    user clicks button    Accept analytics cookies

    cookie should have value    ees_banner_seen    true
    cookie should have value    ees_disable_google_analytics    false
    user clicks button    Hide cookie message
    user checks page does not contain button    Hide cookie message

Validate homepage
    user waits until h1 is visible    Welcome to the Department for Education's official statistics service
    user checks page contains element    id:search

    user waits until h2 is visible    Quick links
    user checks page contains link    Explore publications    css:nav[aria-labelledby="quick-links"]
    user checks page contains link    Browse data catalogue    css:nav[aria-labelledby="quick-links"]
    user checks page contains link with text and url    Create your own tables    /data-tables
    ...    css:nav[aria-labelledby="quick-links"]
    user checks page contains link with text and url    Glossary    /glossary
    ...    css:nav[aria-labelledby="quick-links"]

    user waits until h2 is visible    On this page
    user checks page contains link with text and url    Latest releases    \#latest-releases
    ...    css:nav[aria-labelledby="page-nav"]
    user checks page contains link with text and url    Supporting information    \#supporting-information
    ...    css:nav[aria-labelledby="page-nav"]
    user checks page contains link with text and url    Contact us    \#contact-us
    ...    css:nav[aria-labelledby="page-nav"]
    user checks page contains link with text and url    Related services    \#related-services
    ...    css:nav[aria-labelledby="page-nav"]

    user waits until h2 is visible    Latest releases
    user checks page contains link    Explore all of our statistical releases

    user waits until h2 is visible    Supporting information
    user checks page contains element    link:Methodology
    user checks page contains element    link:Glossary
    user waits until h2 is visible    Related services
    user checks page contains link    Statistics at DfE (opens in new tab)
    user checks page contains link with text and url
    ...    Find and compare school and college profiles service (opens in new tab)
    ...    https://find-compare-schools-colleges.service.gov.uk/
    user checks page contains link    Get information about schools (opens in new tab)
    user checks page contains link    Financial Benchmarking and Insights Tool (opens in new tab)

    user checks page contains element    xpath://h2[text()="Contact us"]

    user checks page contains link with text and url    explore.statistics@education.gov.uk
    ...    mailto:explore.statistics@education.gov.uk

    user checks page does not contain element    css:[data-testid="breadcrumbs--list"]

    user checks page contains link with text and url    Open Government Licence v3.0
    ...    https://www.nationalarchives.gov.uk/doc/open-government-licence/version/3/
    user checks page contains link with text and url    © Crown copyright
    ...    https://www.nationalarchives.gov.uk/information-management/re-using-public-sector-information/uk-government-licensing-framework/crown-copyright/

Validate Feedback page
    user clicks link    feedback form (opens in new tab)
    user selects newly opened window
    user waits until page contains element    xpath://span[text()="Explore Education Statistics"]    %{WAIT_MEDIUM}
    user waits until page contains element    xpath://span[text()="Beta Feedback Survey"]

    user checks url contains    forms.cloud.microsoft/Pages/ResponsePage.aspx

    ${windowhandles}=    Get Window Handles
    Switch Window    ${windowhandles}[1]
    Close Window
    Switch Window    ${windowhandles}[0]

Validate Cookies page
    user clicks link    Cookies
    user waits until h1 is visible    Cookies on explore education statistics    %{WAIT_MEDIUM}

    user checks url contains    %{PUBLIC_URL}/cookies

    user checks breadcrumb count should be    2
    user checks nth breadcrumb contains    1    Home
    user checks nth breadcrumb contains    2    Cookies

Disable google analytics
    user clicks element    id:cookieSettingsForm-googleAnalytics-off
    user clicks button    Save changes
    user waits until page contains    Your cookie settings were saved

    cookie should have value    ees_banner_seen    true
    cookie should have value    ees_disable_google_analytics    true

Enable google analytics
    user reloads page
    user checks page does not contain    Your cookie settings were saved
    user waits until h1 is visible    Cookies on explore education statistics

    sleep    1    # NOTE(mark): Without the wait, the click doesn't select the radio despite the DOM being loaded
    user clicks element    id:cookieSettingsForm-googleAnalytics-on
    user clicks button    Save changes
    user waits until page contains    Your cookie settings were saved
    cookie should have value    ees_banner_seen    true
    cookie should have value    ees_disable_google_analytics    false

Validate Cookies Details page
    user clicks link    Find out more about cookies on explore education statistics
    user waits until h1 is visible    Details about cookies
    user checks url contains    %{PUBLIC_URL}/cookies/details

    user checks breadcrumb count should be    3
    user checks nth breadcrumb contains    1    Home
    user checks nth breadcrumb contains    2    Cookies
    user checks nth breadcrumb contains    3    Details about cookies

    cookie names should be on page

Validate Contact page
    user clicks link containing text    Contact us
    user waits until page contains    Contact explore education statistics
    user waits until page contains    Need help using this service or have a question about the data?
    user waits until page contains    explore.statistics@education.gov.uk
    user waits until page contains    DfE Head of Profession for Statistics
    user waits until page contains    hop.statistics@education.gov.uk

    user checks url contains    %{PUBLIC_URL}/contact-us

    user checks breadcrumb count should be    2
    user checks nth breadcrumb contains    1    Home
    user checks nth breadcrumb contains    2    Contact

Validate Accessibility statement page
    user clicks link    Accessibility statement
    user waits until h1 is visible    Accessibility statement for explore education statistics
    user waits until h2 is visible    How you should be able to use this website

    user checks url contains    %{PUBLIC_URL}/accessibility-statement

    user checks breadcrumb count should be    2
    user checks nth breadcrumb contains    1    Home
    user checks nth breadcrumb contains    2    Accessibility statement

Validate Help and support page
    user clicks link    Help and support
    user waits until h1 is visible    Help and support

    user checks url contains    %{PUBLIC_URL}/help-support

    user checks breadcrumb count should be    2
    user checks nth breadcrumb contains    1    Home
    user checks nth breadcrumb contains    2    Help and support
