*** Settings ***
Library             ../libs/admin_api.py
Resource            ../libs/admin-common.robot
Resource            ../libs/admin/manage-content-common.robot
Resource            ../libs/public-common.robot
Resource            ../libs/public-api-common.robot

Force Tags          Admin    PublicApi    Local    Dev    AltersData

Suite Setup         user signs in as bau1
Suite Teardown      user closes the browser
Test Setup          fail test fast if required
Test Teardown       Run Keyword If Test Failed    record test failure


*** Variables ***
${PUBLICATION_NAME}=    Public API - campus minor manual changes %{RUN_IDENTIFIER}
${RELEASE_1_NAME}=      Financial year 3000-01
${RELEASE_2_NAME}=      Academic year 3010/11
${SUBJECT_1_NAME}=      ${PUBLICATION_NAME} - Subject 1
${SUBJECT_2_NAME}=      ${PUBLICATION_NAME} - Subject 2


*** Test Cases ***
Create publication and release
    ${PUBLICATION_ID}=    user creates test publication via api    ${PUBLICATION_NAME}
    user creates test release via api    ${PUBLICATION_ID}    FY    3000
    user navigates to draft release page from dashboard    ${PUBLICATION_NAME}
    ...    ${RELEASE_1_NAME}

Upload school and campus data file
    user uploads subject that passes screening and waits until complete    ${SUBJECT_1_NAME}    school_and_campus.csv
    ...    school_and_campus.meta.csv    ${PUBLIC_API_FILES_DIR}

Add data guidance to subjects
    user navigates to Data Guidance page and adds data guidance for subject    ${SUBJECT_1_NAME}
    ...    ${SUBJECT_1_NAME} Main guidance content

Create the initial API data set version
    user scrolls to the top of the page
    user clicks link    API data sets
    user waits until h2 is visible    API data sets

    user creates API data set and opens details    ${SUBJECT_1_NAME}

User waits until the initial API data set version's status changes to "Ready"
    user waits until h3 is visible    Draft version details
    user waits until draft API data set status contains    Ready
    user checks summary list contains    Geographic levels    Campus, School
    ...    id:draft-version-summary

Add headline text block to Content page
    user clicks link    Back to API data sets
    user navigates to content page    ${PUBLICATION_NAME}
    user adds headlines text block
    user adds content to headlines text block    Headline text block text

Approve first release
    user approves release for immediate publication

Create a second draft release
    user navigates to publication page from dashboard    ${PUBLICATION_NAME}
    user creates release from publication page    ${PUBLICATION_NAME}    Academic year    3010

# In this new subject, the campus "North Campus" (C0471802) is renamed to "North Site".

Upload subject to second release
    user uploads subject that passes screening and waits until complete    ${SUBJECT_2_NAME}
    ...    school_and_campus_minor_manual.csv    school_and_campus_minor_manual.meta.csv    ${PUBLIC_API_FILES_DIR}

Add data guidance to second release
    user navigates to Data Guidance page and adds data guidance for subject    ${SUBJECT_2_NAME}
    ...    ${SUBJECT_2_NAME} Main guidance content

Create a new version of the API data set
    user scrolls to the top of the page
    user clicks link    API data sets
    user waits until h2 is visible    API data sets

    user waits until h3 is visible    Current live API data sets
    user clicks button in table cell    1    3    Create new version
    ...    testid:live-api-data-sets

    ${modal}=    user waits until modal is visible    Create a new API data set version
    user chooses API data set candidate    ${SUBJECT_2_NAME}
    user clicks button    Confirm new data set version

    user waits until page finishes loading
    user waits until modal is not visible    Create a new API data set version

Validate the location task is incomplete
    user waits until h3 is visible    Draft version tasks
    user waits until parent contains element    testid:map-locations-task    link:Map locations
    user waits until parent contains element    id:map-locations-task-status    text:Incomplete

User clicks on Map locations link
    user clicks link    Map locations
    user waits until h3 is visible    Locations not found in new data set
    user waits until element contains    css:[data-testid="mappable-table-campus"] caption
    ...    1 unmapped location    %{WAIT_LONG}

Validate the 'unmapped location' notification banner
    user waits until h2 is visible    Action required
    user waits until page contains link    There is 1 unmapped campus

Validate the unmapped campus in the 'Campuses' section
    user checks table column heading contains    1    1    Current data set    testid:mappable-table-campus
    user checks table column heading contains    1    2    New data set    testid:mappable-table-campus

    user checks table cell contains    1    1    North Campus    testid:mappable-table-campus
    user checks table cell contains    1    1    C0471802    testid:mappable-table-campus
    user checks table cell contains    1    2    Unmapped    testid:mappable-table-campus

User maps the renamed campus
    user clicks button in table cell    1    4    Map location    testid:mappable-table-campus

    ${modal}=    user waits until modal is visible    Map existing location
    user clicks radio    North Site
    user clicks button    Update location mapping
    user waits until modal is not visible    Map existing location

Verify the campus mapping changes
    user waits until element contains    css:[data-testid="mappable-table-campus"] caption
    ...    1 mapped location    %{WAIT_LONG}

    user checks table cell contains    1    1    North Campus    testid:mappable-table-campus
    user checks table cell contains    1    2    North Site    testid:mappable-table-campus
    user checks table cell contains    1    3    Minor    testid:mappable-table-campus

    user clicks link    Back

Validate the version status of location task is now complete
    user waits until h3 is visible    Draft version tasks
    user waits until parent contains element    id:map-locations-task-status    text:Complete

Confirm finalization of this API data set version
    user clicks button    Finalise this data set version
    user waits for caches to expire
    user waits until h2 is visible    Mappings finalised
    user waits until page contains    Draft API data set version is ready to be published

Add headline text block to Content page for the second release
    user navigates to content page    ${PUBLICATION_NAME}
    user adds headlines text block
    user adds content to headlines text block    Headline text block text

Approve second release
    user approves release for immediate publication

Get public second release link
    ${PUBLIC_RELEASE_2_LINK}=    user gets url public release will be accessible at
    Set Suite Variable    ${PUBLIC_RELEASE_2_LINK}

Verify newly published release is public
    user navigates to public release page    ${PUBLIC_RELEASE_2_LINK}    ${PUBLICATION_NAME}    ${RELEASE_2_NAME}

User navigates to the new data set version on the data catalogue page
    user navigates to data catalogue page on public frontend

    user clicks element    name:search
    user presses keys    ${PUBLICATION_NAME}
    user clicks radio    API data sets only

    user waits until page finishes loading
    user clicks link containing text    ${SUBJECT_2_NAME}
    user waits until page finishes loading
    user waits until h1 is visible    ${SUBJECT_2_NAME}

User verifies the renamed campus in the 'API data set changelog' section
    user waits until h3 is visible    Minor changes for version 1.1
    ${minor_changes_section}=    get child element    id:apiChangelog    testid:minor-changes

    ${updated_campus_options}=    user checks element contains child element    ${minor_changes_section}
    ...    xpath://div[starts-with(@data-testid, "updated-locationOptions")][h4[contains(., "Updated Campus location options")]]
    ${updated_north_campus}=    user checks element contains child element    ${updated_campus_options}
    ...    xpath://li[@data-testid="updated-item" and contains(., "North Campus")]
    user checks element contains    ${updated_north_campus}    label changed to: North Site

User verifies no major changes are present
    user checks page does not contain element    testid:major-changes
