*** Settings ***
Library             ../libs/admin_api.py
Library             ../libs/dates_and_times.py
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
${PUBLICATION_NAME}=                        Public API - patch manual changes %{RUN_IDENTIFIER}
${RELEASE_1_NAME}=                          Financial year 3000-01
${SUBJECT_1_NAME}=                          ${PUBLICATION_NAME} - Subject 1
${MAPPABLE_INDICATORS_TABLE_SELECTOR}=      testid:mappable-table-default
${NEW_INDICATORS_TABLE_SELECTOR}=           testid:new-items-table-default
${AUTOMAPPED_INDICATORS_TABLE_SELECTOR}=    testid:auto-mapped-table-default


*** Test Cases ***
Create publication and release
    ${PUBLICATION_ID}=    user creates test publication via api    ${PUBLICATION_NAME}
    user creates test release via api    ${PUBLICATION_ID}    FY    3000
    user navigates to draft release page from dashboard    ${PUBLICATION_NAME}
    ...    ${RELEASE_1_NAME}

Verify release summary
    user checks page contains element    xpath://li/a[text()="Summary" and contains(@aria-current, 'page')]
    user verifies release summary    Financial year    3000-01    Accredited official statistics

Upload datafile
    user uploads subject and waits until complete    ${SUBJECT_1_NAME}    absence_school.csv    absence_school.meta.csv
    ...    ${PUBLIC_API_FILES_DIR}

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

Check error that blocks replacing a draft patch data set version is displayed
    user clicks link    Back to API data sets
    user clicks link    Data uploads
    # TODO: EES-6418 removes this 'user reloads page' workaround after fixing related frontend bug.
    user reloads page
    user waits until page contains data uploads table
    user uploads subject replacement
    ...    ${SUBJECT_1_NAME}
    ...    absence_school.csv
    ...    absence_school.meta.csv
    ...    ${PUBLIC_API_FILES_DIR}
    ...    EXPECT_UPLOAD_TO_SUCCEED=False
    user waits until element is visible    testid:errorSummary    %{WAIT_SMALL}
    user waits until page contains    cannot be replaced as it is targeting an existing draft API data set

Add headline text block to Content page
    user navigates to content page    ${PUBLICATION_NAME}
    user adds headlines text block
    user adds content to headlines text block    Headline text block text

Approve first release
    user approves release for immediate publication

Create amendment for patch replacement
    user creates amendment for release    ${PUBLICATION_NAME}    ${RELEASE_1_NAME}

Upload replacement data that result in major API version
    user uploads subject replacement    ${SUBJECT_1_NAME}    absence_school_major_auto.csv
    ...    absence_school_major_auto.meta.csv    ${PUBLIC_API_FILES_DIR}
    user waits until page contains element    testid:Data file replacements table
    user confirms replacement upload    ${SUBJECT_1_NAME}    Error
    user clicks link in table cell    1    4    View details    testid:Data file replacements table

    user waits until page contains element    testid:Replacement Title
    user checks table column heading contains    1    1    Original file
    user checks table column heading contains    1    2    Replacement file
    user checks headed table body row cell contains    Data file import status    2    Complete
    user checks headed table body row cell contains    API data set status    2    Action required
    ...    wait=%{WAIT_DATA_FILE_IMPORT}

Verify the pending data replacement summary results in errors
    user waits until h3 is visible    API data set locations: OK
    user waits until h3 is visible    API data set filters: ERROR
    user waits until h3 is visible    API data set indicators: OK
    user waits until h3 is visible    API data set has to be finalized: ERROR
    user waits until parent contains element    id:main-content    text:Cancel data replacement

Validate major version override is required on Api Data Set Details page
    user clicks link    go to the API data sets tab
    user waits until page contains element    testid:major-version-override-warning
    user checks checkbox input is not checked    id:majorChangesAcknowledged
    user checks element is disabled    xpath://button[text()="Finalise this data set version"]

Cancel data replacement which results in major API version
    user clicks link    Data and files
    user waits until h2 is visible    Uploaded data files    %{WAIT_MEDIUM}
    user clicks link containing text    View details    testId:Actions
    user waits until h2 is visible    Pending data replacement    %{WAIT_MEDIUM}
    user clicks button    Cancel data replacement
    ${modal}=    user waits until modal is visible    Cancel data replacement and remove draft API
    user clicks button    Confirm
    user waits until modal is not visible    Cancel data replacement and remove draft API

Upload replacement data
    user uploads subject replacement    ${SUBJECT_1_NAME}    absence_school_minor_manual.csv
    ...    absence_school_minor_manual.meta.csv    ${PUBLIC_API_FILES_DIR}
    user waits until page contains element    testid:Data file replacements table
    user confirms replacement upload    ${SUBJECT_1_NAME}    Error
    user clicks link in table cell    1    4    View details    testid:Data file replacements table

    user waits until page contains element    testid:Replacement Title
    user checks table column heading contains    1    1    Original file
    user checks table column heading contains    1    2    Replacement file
    user checks headed table body row cell contains    Data file import status    2    Complete
    user checks headed table body row cell contains    API data set status    2    Action required
    ...    wait=%{WAIT_DATA_FILE_IMPORT}

Verify the pending data replacement summary
    user waits until h3 is visible    API data set locations: ERROR
    user waits until h3 is visible    API data set filters: ERROR
    user waits until h3 is visible    API data set indicators: ERROR
    user waits until h3 is visible    API data set has to be finalized: ERROR
    user waits until parent contains element    id:main-content    text:Cancel data replacement

Validate error summary is displayed on Api Data Set Details page
    user clicks link    go to the API data sets tab
    user waits until h2 is visible
    ...    This API data set can not be published until mapping has been completed.

Validate the summary contents inside the 'Live version details' table
    user waits until h3 is visible    Live version details
    user checks summary list contains    Version    v1.0    id:live-version-summary
    user checks summary list contains    Status    Published    id:live-version-summary
    user checks summary list contains    Release    ${RELEASE_1_NAME}    id:live-version-summary
    user checks summary list contains    Data set file    ${SUBJECT_1_NAME}    id:live-version-summary
    user checks summary list contains    Geographic levels    Local authority, National, Regional, School, Ward
    ...    id:live-version-summary
    user checks summary list contains    Time periods    2020/21 to 2022/23    id:live-version-summary
    user checks summary list contains    Indicators    Enrolments    id:live-version-summary
    user checks summary list contains    Indicators    Number of authorised sessions    id:live-version-summary
    user checks summary list contains    Indicators    Number of possible sessions    id:live-version-summary
    user checks summary list contains    Filters    Academy type    id:live-version-summary
    user checks summary list contains    Filters    National Curriculum year    id:live-version-summary
    user checks summary list contains    Actions    View live data set (opens in new tab)
    ...    id:live-version-summary

Validate the summary contents inside the 'draft version details' table
    user waits until h3 is visible    Draft version details
    user checks summary list contains    Version    v1.0.1    id:draft-version-summary    wait=%{WAIT_LONG}
    user checks summary list contains    Status    Action required    id:draft-version-summary
    ...    wait=%{WAIT_LONG}
    user checks summary list contains    Release    ${RELEASE_1_NAME}    id:draft-version-summary
    user checks summary list contains    Data set file    ${SUBJECT_1_NAME}    id:draft-version-summary
    user checks summary list contains    Geographic levels    Local authority, National, Regional, School, Ward
    ...    id:draft-version-summary
    user checks summary list contains    Time periods    2020/21 to 2022/23    id:draft-version-summary
    user checks summary list contains    Indicators    Number of enrolments    id:draft-version-summary
    user checks summary list contains    Indicators    Number of authorised sessions    id:draft-version-summary
    user checks summary list contains    Indicators    Number of possible sessions    id:draft-version-summary
    user checks summary list contains    Filters    Academy type    id:draft-version-summary
    user checks summary list contains    Filters    National Curriculum year    id:draft-version-summary

Validate the version task statuses inside the 'Draft version task' section
    user waits until h3 is visible    Draft version tasks
    user waits until parent contains element    testid:map-locations-task    link:Map locations
    user waits until parent contains element    id:map-locations-task-status    text:Action required
    user waits until parent contains element    testid:map-filters-task    link:Map filters
    user waits until parent contains element    id:map-filters-task-status    text:Action required
    user waits until parent contains element    testid:map-indicators-task    link:Map indicators
    user waits until parent contains element    id:map-indicators-task-status    text:Action required

User clicks on Map locations link
    user clicks link    Map locations
    user waits until h3 is visible    Locations not found in new data set
    user waits until element contains    css:[data-testid="mappable-table-ward"] caption
    ...    1 unmapped location    %{WAIT_LONG}

Validate the 'unmapped location' notification banner
    user waits until h2 is visible    Action required
    user waits until page contains link    There is 1 unmapped ward

Validate the row headings and its contents in the 'Wards' section
    user checks table column heading contains    1    1    Current data set
    user checks table column heading contains    1    2    New data set

    user checks table column heading contains    1    3    Type
    user checks table column heading contains    1    4    Actions

    user checks table cell contains    1    1    St. Agnes
    user checks table cell contains    1    2    Unmapped
    user checks table cell contains    1    3    N/A

User edits location mapping
    user clicks button in table cell    1    4    Map location

    ${modal}=    user waits until modal is visible    Map existing location
    user clicks radio    St Agnes
    user clicks button    Update location mapping
    user waits until modal is not visible    Map existing location

Verify location mapping changes
    user waits until element contains    css:[data-testid="mappable-table-ward"] caption
    ...    1 mapped location    %{WAIT_LONG}

Validate the row headings and its contents in the 'Wards' section after mapping
    user waits until h3 is visible    Locations not found in new data set
    user checks table column heading contains    1    1    Current data set
    user checks table column heading contains    1    2    New data set

    user checks table column heading contains    1    3    Type
    user checks table column heading contains    1    4    Actions

    user checks table cell contains    1    1    St. Agnes
    user checks table cell contains    1    2    St Agnes
    user checks table cell contains    1    3    Minor

    user clicks link    Back

Validate the version status of location task is now complete
    user waits until h3 is visible    Draft version tasks
    user waits until parent contains element    testid:map-locations-task    link:Map locations
    user waits until parent contains element    id:map-locations-task-status    text:Complete
    user waits until parent contains element    testid:map-filters-task    link:Map filters
    user waits until parent contains element    id:map-filters-task-status    text:Action required
    user waits until parent contains element    testid:map-indicators-task    link:Map indicators
    user waits until parent contains element    id:map-indicators-task-status    text:Action required

User clicks on Map filters link
    user clicks link    Map filters
    user waits until h3 is visible    Filter options not found in new data set
    user waits until element contains    css:[data-testid="mappable-table-schoolType"] caption
    ...    1 unmapped filter option    %{WAIT_LONG}

Validate the 'unmapped filter option' notification banner
    user waits until h2 is visible    Action required
    user waits until page contains link    There is 1 unmapped School type filter option

Validate the row headings and its contents in the 'filter options' section
    user checks table column heading contains    1    1    Current data set
    user checks table column heading contains    1    2    New data set

    user checks table column heading contains    1    3    Type
    user checks table column heading contains    1    4    Actions

    user checks table cell contains    1    1    Total
    user checks table cell contains    1    2    Unmapped
    user checks table cell contains    1    3    N/A

User edits filter mapping
    user clicks button in table cell    1    4    Map filter option

    ${modal}=    user waits until modal is visible    Map existing filter option
    user clicks radio    State-funded primary and secondary
    user clicks button    Update filter option mapping
    user waits until modal is not visible    Map existing filter option

Verify filter mapping changes
    user waits until element contains    css:[data-testid="mappable-table-schoolType"] caption
    ...    1 mapped filter option    %{WAIT_LONG}

Validate the row headings and its contents in the 'filters options' section after mapping
    user waits until h3 is visible    Filter options not found in new data set
    user checks table column heading contains    1    1    Current data set
    user checks table column heading contains    1    2    New data set

    user checks table column heading contains    1    3    Type
    user checks table column heading contains    1    4    Actions

    user checks table cell contains    1    1    Total
    user checks table cell contains    1    2    State-funded primary and secondary
    user checks table cell contains    1    3    Minor

    user clicks link    Back

Validate error summary when only indicator mappings are incomplete
    user waits until h2 is visible
    ...    This API data set can not be published until mapping has been completed.
    user waits until parent contains element    id:map-locations-task-status    text:Complete
    user waits until parent contains element    id:map-filters-task-status    text:Complete
    user waits until parent contains element    id:map-indicators-task-status    text:Action required

User clicks on Map indicators link
    user clicks link    Map indicators
    user waits until h3 is visible    Indicators not found in new data set (1)
    user waits until element contains    css:[data-testid="mappable-table-default"] caption
    ...    1 unmapped indicator    %{WAIT_LONG}

Validate the 'unmapped indicators' notification banner
    user waits until h2 is visible    Action required
    user waits until page contains link    There is 1 unmapped indicator

Validate the row headings and its contents in the 'mappable indicators' section
    user checks table column heading contains    1    1    Current data set    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table column heading contains    1    2    New data set    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table column heading contains    1    3    Type    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table column heading contains    1    4    Actions    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}

    user checks table cell contains    1    1    Enrolments    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table cell contains    1    2    Unmapped    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table cell contains    1    3    N/A    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}

Validate the row headings and its contents in the 'mappable indicators' section before mapping
    user waits until h3 is visible    Indicators not found in new data set (1)
    user checks table column heading contains    1    1    Current data set    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table column heading contains    1    2    New data set    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table column heading contains    1    3    Type    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table column heading contains    1    4    Actions    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}

    user checks table cell contains    1    1    Enrolments    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table cell contains    1    2    Unmapped    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table cell contains    1    3    N/A    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}

Validate the row headings and its contents in the 'new indicators' section before mapping
    user waits until h3 is visible    Indicators not found in old data set (1)
    user checks page does not contain    No new indicators.
    user checks table column heading contains    1    1    Current data set    ${NEW_INDICATORS_TABLE_SELECTOR}
    user checks table column heading contains    1    2    New data set    ${NEW_INDICATORS_TABLE_SELECTOR}
    user checks table column heading contains    1    3    Type    ${NEW_INDICATORS_TABLE_SELECTOR}

    user checks table cell contains    1    1    Not applicable    ${NEW_INDICATORS_TABLE_SELECTOR}
    user checks table cell contains    1    2    Number of enrolments    ${NEW_INDICATORS_TABLE_SELECTOR}
    user checks table cell contains    1    3    Minor    ${NEW_INDICATORS_TABLE_SELECTOR}

User maps original indicator to an indicator in the new data set version
    user clicks button in table cell    1    4    Map indicator    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}

    ${modal}=    user waits until modal is visible    Map existing indicator
    user clicks radio    Number of enrolments
    user clicks button    Update indicator mapping
    user waits until modal is not visible    Map existing indicator

Verify mapping the original indicator to a target indicator are reflected in the caption tag
    user waits until element contains    css:[data-testid="mappable-table-default"] caption
    ...    1 mapped indicator    %{WAIT_LONG}

Validate the row headings and its contents in the 'mappable indicators' section after mapping
    user waits until h3 is visible    Indicators not found in new data set (1)
    user checks table cell contains    1    1    Enrolments    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table cell contains    1    2    Number of enrolments    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}
    user checks table cell contains    1    3    Minor    ${MAPPABLE_INDICATORS_TABLE_SELECTOR}

Validate the row headings and its contents in the 'new indicators' section after mapping
    user waits until h3 is visible    Indicators not found in old data set (0)
    user checks page contains    No new indicators.
    User checks page does not contain element    ${NEW_INDICATORS_TABLE_SELECTOR}
    user clicks link    Back

Validate the version status of indicators task is now complete
    user waits until h3 is visible    Draft version tasks
    user waits until parent contains element    testid:map-locations-task    link:Map locations
    user waits until parent contains element    id:map-locations-task-status    text:Complete
    user waits until parent contains element    testid:map-filters-task    link:Map filters
    user waits until parent contains element    id:map-filters-task-status    text:Complete
    user waits until parent contains element    testid:map-indicators-task    link:Map indicators
    user waits until parent contains element    id:map-indicators-task-status    text:Complete

Confirm finalization of this API data set version
    user clicks button    Finalise this data set version
    user waits for caches to expire
    user waits until h2 is visible    Mappings finalised
    user waits until page contains    Draft API data set version is ready to be published

Unfinalise the patch API data set version
    user clicks button    Unfinalise this data set version
    ${modal}=    user waits until modal is visible    Unfinalise this data set version
    user waits until parent contains element
    ...    ${modal}
    ...    text:Unfinalising this data set version will return it to the mapping step and allow you to edit its mappings again.
    user clicks button    Unfinalise data set version
    user waits until modal is not visible    Unfinalise this data set version
    user waits until h3 is visible    Draft version tasks
    user waits until parent contains element    testid:map-locations-task    link:Map locations
    user waits until parent contains element    testid:map-filters-task    link:Map filters
    user waits until parent contains element    testid:map-indicators-task    link:Map indicators
    user waits until page contains    Finalise this data set version

Re-finalise the same patch API data set version
    user clicks button    Finalise this data set version
    user waits for caches to expire
    user waits until h2 is visible    Mappings finalised
    user waits until page contains    Draft API data set version is ready to be published
    user waits until page contains    Unfinalise this data set version

Verify that API summary tags have status OK and then press 'confirm data replacement'
    user clicks link    Back to API data sets
    user clicks link    Data uploads
    user clicks link containing text    View details    testId:Actions
    user waits until h3 is visible    API data set locations: OK
    user waits until h3 is visible    API data set filters: OK
    user waits until h3 is visible    API data set indicators: OK
    user waits until h3 is visible    API data set has to be finalized: OK
    user waits until parent contains element    id:main-content    text:Cancel data replacement
    user waits until parent contains element    id:main-content    text:Confirm data replacement
    user clicks button    Confirm data replacement
    user waits until h2 is visible    Data replacement complete

Navigate to 'Content' page for amendment
    user clicks link    Back
    user navigates to content page    ${PUBLICATION_NAME}

Add release note for amendment
    User clicks button    Add note    id:release-notes
    user enters text into element    id:create-release-note-form-reason    Test release note
    user clicks button    Save note
    ${date}=    get london date
    user waits until element contains    css:#release-notes li:nth-of-type(1) time    ${date}
    user waits until element contains    css:#release-notes li:nth-of-type(1) p    Test release note

Approve amendment release
    user approves release for immediate publication
