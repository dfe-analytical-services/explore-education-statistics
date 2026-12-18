*** Settings ***
Library             ../../libs/admin_api.py
Resource            ../../libs/admin-common.robot

Suite Setup         user signs in as bau1
Suite Teardown      user closes the browser
Test Setup          fail test fast if required

Force Tags          Admin    Local    Dev    AltersData


*** Variables ***
${PUBLICATION_NAME}=                    Upload campus geographic levels %{RUN_IDENTIFIER}
${SCHOOL_AND_CAMPUS_SUBJECT_NAME}=      School and campus subject
${MIXED_SUBJECT_NAME}=                  National, LA, school and campus subject


*** Test Cases ***
Create test publication and release via api
    ${publication_id}=    user creates test publication via api    ${PUBLICATION_NAME}
    user creates test release via api    ${publication_id}    AY    2025

Navigate to 'Data and files' page
    user navigates to draft release page from dashboard    ${PUBLICATION_NAME}
    ...    Academic year 2025/26

    user clicks link    Data and files
    user waits until h1 is visible    ${PUBLICATION_NAME}

Upload school and campus data file
    user uploads subject that passes screening and waits until complete    ${SCHOOL_AND_CAMPUS_SUBJECT_NAME}
    ...    school_and_campus.csv    school_and_campus.meta.csv    ${FILES_DIR}

Upload mixed data file containing national, local authority, school and campus rows
    user uploads subject that passes screening and waits until complete    ${MIXED_SUBJECT_NAME}
    ...    national_la_school_and_campus.csv    national_la_school_and_campus.meta.csv    ${FILES_DIR}

Navigate to 'Content' page preview
    user clicks link    Content
    user waits until h2 is visible    ${PUBLICATION_NAME}
    user clicks radio    Preview release page
    user waits until h2 is visible    ${PUBLICATION_NAME}

    user clicks link    Explore and download data
    user waits until h2 is visible    Explore data used in this release

Check school and campus data is available in the table tool
    # A file containing only School and Campus data counts as a sole geographic level,
    # so neither level is CSV only.
    ${datasets_section}=    user gets testid element    datasets-section
    ${data_set}=    user gets data set list item    ${SCHOOL_AND_CAMPUS_SUBJECT_NAME}    ${datasets_section}
    user checks element should contain    ${data_set}    School
    user checks element should contain    ${data_set}    Campus
    user checks element should not contain    ${data_set}    CSV only

Check school and campus data in a mixed data file is CSV only
    ${datasets_section}=    user gets testid element    datasets-section
    ${data_set}=    user gets data set list item    ${MIXED_SUBJECT_NAME}    ${datasets_section}
    user checks element should contain    ${data_set}    National
    user checks element should contain    ${data_set}    Local authority
    user checks element should contain    ${data_set}    School (CSV only)
    user checks element should contain    ${data_set}    Campus (CSV only)


*** Keywords ***
user gets data set list item
    [Arguments]    ${title}    ${parent}
    FOR    ${index}    IN RANGE    1    3
        ${item}=    user gets list item element    testid:release-data-list    ${index}    ${parent}
        ${text}=    Get Text    ${item}
        IF    $title in $text    RETURN    ${item}
    END
    Fail    Could not find data set list item '${title}'
