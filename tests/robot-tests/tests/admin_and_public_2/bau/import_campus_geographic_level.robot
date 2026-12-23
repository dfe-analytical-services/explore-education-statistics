*** Settings ***
Documentation       Checks that the importer validates campus rows. The data files are copies of the Data Processor's
...                 unit test resources. They fail screening, as their only filter has a single value, so each upload
...                 overrides the screener and the importer decides if the file is accepted.

Library             ../../libs/admin_api.py
Resource            ../../libs/admin-common.robot

Suite Setup         user signs in as bau1
Suite Teardown      user closes the browser
Test Setup          fail test fast if required

Force Tags          Admin    Local    Dev    AltersData


*** Variables ***
${PUBLICATION_NAME}=                    Import campus geographic level %{RUN_IDENTIFIER}
${MISSING_PARENT_SUBJECT_NAME}=         Campus rows missing parent subject
${NO_PARENT_COLUMNS_SUBJECT_NAME}=      Campus rows no parent columns subject
${SCHOOL_AND_CAMPUS_SUBJECT_NAME}=      School and campus rows subject
${MIXED_SUBJECT_NAME}=                  Ignored school and campus rows subject
${MISSING_PARENT_ERROR}=                Campus must have a school, provider or institution


*** Test Cases ***
Create test publication and release via api
    ${publication_id}=    user creates test publication via api    ${PUBLICATION_NAME}
    user creates test release via api    ${publication_id}    AY    2025

Navigate to 'Data and files' page
    user navigates to draft release page from dashboard    ${PUBLICATION_NAME}
    ...    Academic year 2025/26

    user clicks link    Data and files
    user waits until h1 is visible    ${PUBLICATION_NAME}

Check importer rejects campus rows with no school, provider or institution
    user uploads subject and waits until import fails    ${MISSING_PARENT_SUBJECT_NAME}
    ...    campus-rows-missing-parent.csv    campus-rows-missing-parent.meta.csv
    # The other rows have a school, provider or institution, so have no errors.
    user checks import errors are    ${MISSING_PARENT_SUBJECT_NAME}
    ...    Error at row 4: ${MISSING_PARENT_ERROR}
    ...    Error at row 5: ${MISSING_PARENT_ERROR}

Check importer rejects campus rows in a file with no school, provider or institution columns
    user uploads subject and waits until import fails    ${NO_PARENT_COLUMNS_SUBJECT_NAME}
    ...    campus-rows-no-parent-columns.csv    campus-rows-no-parent-columns.meta.csv
    user checks import errors are    ${NO_PARENT_COLUMNS_SUBJECT_NAME}
    ...    Error at row 1: ${MISSING_PARENT_ERROR}

Check importer accepts school and campus rows
    user uploads subject and waits until complete    ${SCHOOL_AND_CAMPUS_SUBJECT_NAME}
    ...    school-and-campus-rows.csv    school-and-campus-rows.meta.csv

Check importer accepts school and campus rows in a file with other geographic levels
    user uploads subject and waits until complete    ${MIXED_SUBJECT_NAME}
    ...    ignored-school-and-campus-rows.csv    ignored-school-and-campus-rows.meta.csv

Navigate to 'Content' page preview
    user clicks link    Content
    user waits until h2 is visible    ${PUBLICATION_NAME}
    user clicks radio    Preview release page
    user waits until h2 is visible    ${PUBLICATION_NAME}

    user clicks link    Explore and download data
    user waits until h2 is visible    Explore data used in this release

Check school and campus rows are not CSV only
    ${data_set}=    user gets data set list item    ${SCHOOL_AND_CAMPUS_SUBJECT_NAME}
    user checks element should contain    ${data_set}    School
    user checks element should contain    ${data_set}    Campus
    user checks element should not contain    ${data_set}    CSV only

Check school and campus rows in a file with other geographic levels are CSV only
    ${data_set}=    user gets data set list item    ${MIXED_SUBJECT_NAME}
    user checks element should contain    ${data_set}    Local authority
    user checks element should contain    ${data_set}    School (CSV only)
    user checks element should contain    ${data_set}    Campus (CSV only)


*** Keywords ***
user uploads subject and waits until import fails
    [Arguments]    ${subject_name}    ${subject_file}    ${meta_file}
    upload subject    ${subject_name}    ${subject_file}    ${meta_file}
    user waits for screening to complete    ${subject_name}
    user confirms upload to complete import    ${subject_name}    WAIT_FOR_IMPORT_TO_COMPLETE=False
    # Match the exact status, as 'Failed' is also part of 'Failed screening'.
    user waits until page contains element
    ...    xpath://*[@data-testid="${subject_name}-status"]//strong[normalize-space(.)="Failed"]
    ...    %{WAIT_DATA_FILE_IMPORT}

user checks import errors are
    [Arguments]    ${subject_name}    @{expected_errors}
    ${row}=    user gets table row    ${subject_name}    testid:Data files table
    user clicks button    View details    ${row}
    ${modal}=    user waits until modal is visible    Data file details
    user opens details dropdown    See errors    ${modal}
    ${items}=    Get WebElements    xpath://details[summary[contains(., "See errors")]]//li
    ${errors}=    Evaluate    [item.text for item in $items]
    Should Be Equal    ${errors}    ${expected_errors}
    user clicks button    Close    ${modal}
    user waits until modal is not visible    Data file details

user gets data set list item
    [Arguments]    ${subject_name}
    ${section}=    user gets testid element    datasets-section
    ${item}=    get child element    ${section}    xpath:.//li[contains(., "${subject_name}")]
    RETURN    ${item}
