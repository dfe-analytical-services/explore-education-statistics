*** Settings ***
Documentation       Checks that the screener validates campus rows, before the importer is involved. No screener failure is
...                 overridden here. The importer's own validation is covered by import_campus_geographic_level.robot.
...                 The data files are copies of eesyscreener's test files, and each invalid file fails a single check.

Library             ../../libs/admin_api.py
Resource            ../../libs/admin-common.robot

Suite Setup         user signs in as bau1
Suite Teardown      user closes the browser
Test Setup          fail test fast if required

# TODO EES-7940: Add the Dev tag when Dev uses a version of eesyscreener that has the campus checks.
Force Tags          Admin    Local    AltersData


*** Variables ***
${PUBLICATION_NAME}=                Screen campus geographic level %{RUN_IDENTIFIER}
${CAMPUS_SCREENER_FILES_DIR}=       ${FILES_DIR}campus-screener-files${/}
${SCREENER_RESULT_ROWS}=            xpath://*[@id="screener-results-filtered"]//tr[@data-testid="screener-result-table-row"]


*** Test Cases ***
Create test publication and release via api
    ${publication_id}=    user creates test publication via api    ${PUBLICATION_NAME}
    user creates test release via api    ${publication_id}    AY    2025

Navigate to 'Data and files' page
    user navigates to draft release page from dashboard    ${PUBLICATION_NAME}
    ...    Academic year 2025/26

    user clicks link    Data and files
    user waits until h1 is visible    ${PUBLICATION_NAME}

Check screener rejects a campus code in the wrong format
    user uploads file and checks only screener failure is    campus_code_format    geog_campus_code
    ...    The following campus_code value is not in the expected format: '0781700'.

Check screener rejects a campus with no school, provider or institution
    # The importer also has this rule, but the screener stops the file first.
    user uploads file and checks only screener failure is    campus_parent_blank    geog_campus_parent
    ...    2 Campus rows do not have both the code and name of a parent School, Provider or Institution.

Check screener rejects campuses with more than one type of parent
    user uploads file and checks only screener failure is    campus_parent_types    geog_campus_parent_type
    ...    Campus rows have more than one type of parent completed: 'School', 'Institution'.

Check screener rejects campuses when their parent has no rows
    user uploads file and checks only screener failure is    campus_parent_no_rows    geog_campus_parent_rows
    ...    There are Campus rows with a parent School, but no School rows in the file.

Check screener rejects a campus with more than one parent
    user uploads file and checks only screener failure is    campus_dupe_parent    geog_campus_dupe_parent
    ...    The following campus_code value appears under more than one parent: 'M0781701'.

Check valid school and campus rows pass screening and are imported
    user uploads file and checks it passes screening    campus_school
    user confirms upload to complete import    campus_school

Check valid provider and campus rows pass screening and are imported
    user uploads file and checks it passes screening    campus_provider
    user confirms upload to complete import    campus_provider

Check valid institution and campus rows pass screening and are imported
    user uploads file and checks it passes screening    campus_institution
    user confirms upload to complete import    campus_institution


*** Keywords ***
user opens screener failures and warnings
    [Arguments]    ${file}    ${heading}
    ${row}=    user gets table row    ${file}    testid:Data files table
    user clicks button    View details    ${row}
    user waits until modal is visible    Data set details
    user waits until h3 is visible    ${heading}

user uploads file and checks only screener failure is
    [Arguments]    ${file}    ${check}    ${message}
    upload subject    ${file}    ${file}.csv    ${file}.meta.csv    ${CAMPUS_SCREENER_FILES_DIR}
    user waits for screening to complete    ${file}
    user waits until subject has status    ${file}    Failed screening

    user opens screener failures and warnings    ${file}    Screener test failures
    ${failures}=    Get WebElements    ${SCREENER_RESULT_ROWS}\[td[2][normalize-space(.)="Fail"]]
    Length Should Be    ${failures}    1
    ${failure_lines}=    Evaluate    $failures[0].text.splitlines()
    Should Match Regexp    ${failure_lines}[0]    ^(check_)?${check}$
    Should Contain    ${failure_lines}[1]    ${message}

    # Leave the modal without importing the file.
    user clicks modal button    Cancel
    user waits until modal is not visible    Data set details

user uploads file and checks it passes screening
    [Arguments]    ${file}
    upload subject    ${file}    ${file}.csv    ${file}.meta.csv    ${CAMPUS_SCREENER_FILES_DIR}
    user waits for screening to complete    ${file}
    user waits until subject has status    ${file}    Pending review

    # EES adds this reminder to every file, so there are no failures or warnings from the screener itself.
    user opens screener failures and warnings    ${file}    Screener test warnings
    ${results}=    Get WebElements    ${SCREENER_RESULT_ROWS}
    Length Should Be    ${results}    1
    ${result_text}=    Get Text    ${results}[0]
    Should Contain    ${result_text}    External screening
    user clicks modal button    Cancel
    user waits until modal is not visible    Data set details
