*** Settings ***
Library             ../../libs/admin_api.py
Resource            ../../libs/admin-common.robot

Suite Setup         user signs in as bau1
Suite Teardown      user closes the browser
Test Setup          fail test fast if required

Force Tags          Admin    Local    Dev    AltersData


*** Variables ***
${PUBLICATION_NAME}=            Table tool campuses %{RUN_IDENTIFIER}
${SUBJECT_NAME}=                School and campus subject
${SCHOOL_ACCORDION_XPATH}=      //*[@data-testid="locations-school-accordion"]
${SCHOOL_ACCORDION}=            xpath:${SCHOOL_ACCORDION_XPATH}


*** Test Cases ***
Create test publication and release via api
    ${publication_id}=    user creates test publication via api    ${PUBLICATION_NAME}
    user creates test release via api    ${publication_id}    AY    2025

Upload school and campus data file
    user navigates to draft release page from dashboard    ${PUBLICATION_NAME}
    ...    Academic year 2025/26
    user uploads subject that passes screening and waits until complete    ${SUBJECT_NAME}    school_and_campus.csv
    ...    school_and_campus.meta.csv    ${FILES_DIR}

Start creating a data block
    user clicks link    Data blocks
    user waits until h2 is visible    Data blocks
    user clicks link    Create data block
    user waits until table tool wizard step is available    1    Select a data set

Select the school and campus subject
    user waits until page contains    ${SUBJECT_NAME}    %{WAIT_SMALL}
    user clicks radio    ${SUBJECT_NAME}
    user clicks element    id:publicationDataStepForm-submit
    user waits until table tool wizard step is available    2    Choose Schools    %{WAIT_MEDIUM}
    user waits until page contains element    xpath://*[@data-testid="wizardStep-2"]//h4/span[text()="Choose Schools"]

Check campuses are not a separate location level
    user checks page contains button    School
    user checks page does not contain button    Campus

Check every school is listed with its URN
    user waits until page contains element    xpath:${SCHOOL_ACCORDION_XPATH}//button[@aria-expanded="true"]
    user checks checkbox is not checked    Test College One
    user checks checkbox is not checked    Test College Two
    user checks checkbox is not checked    Test College Three
    user checks checkbox is not checked    Test College Four
    user checks element contains    ${SCHOOL_ACCORDION}    URN: 130801
    user checks element contains    ${SCHOOL_ACCORDION}    URN: 130804

Check campuses are hidden until shown
    user checks page does not contain element    testid:Test College One campuses
    user checks element contains button containing text    ${SCHOOL_ACCORDION}
    ...    Show campuses for Test College One
    user checks element contains button containing text    ${SCHOOL_ACCORDION}
    ...    Show campuses for Test College Three
    # Test College Four has no campuses
    user checks element does not contain button containing text    ${SCHOOL_ACCORDION}
    ...    for Test College Four

Show and hide the campuses of a school
    user clicks button    Show campuses for Test College One    ${SCHOOL_ACCORDION}
    ${campuses}=    user gets testid element    Test College One campuses
    user checks element contains    ${campuses}    Test College One Main Site
    user checks element contains    ${campuses}    Town Centre Campus
    user checks element contains    ${campuses}    Riverside Main Site
    user checks element contains    ${campuses}    Riverside Technology Campus
    user checks element contains    ${campuses}    Campus code: C0281502
    # Campus names aren't suffixed with their code when they repeat across schools
    user checks campus checkbox is not checked    Test College One    Unassigned students

    # Showing the campuses doesn't select the school
    user checks checkbox is not checked    Test College One

    user clicks button    Hide campuses for Test College One    ${SCHOOL_ACCORDION}
    user checks page does not contain element    testid:Test College One campuses

Search for a campus by name
    user enters text into element    id:locations-school-search    North
    user waits until page does not contain element    xpath:${SCHOOL_ACCORDION_XPATH}//label[text()="Test College Two"]
    ${campuses}=    user gets testid element    Test College Three campuses
    user checks element contains    ${campuses}    North Campus
    user checks element does not contain    ${campuses}    Unassigned students

    user clicks button    Show all campuses (3) for Test College Three    ${SCHOOL_ACCORDION}
    user checks element contains    ${campuses}    Unassigned students

    user clears element text    id:locations-school-search
    user waits until page contains element    xpath:${SCHOOL_ACCORDION_XPATH}//label[text()="Test College Two"]

Select a school and campuses
    user clicks checkbox    Test College One
    user clicks campus checkbox    Test College Three    North Campus
    user clicks campus checkbox    Test College Three    Unassigned students
    user checks testid element contains    locations.school-count    3 selected

    user clicks element    id:locationFiltersForm-submit
    user waits until table tool wizard step is available    3    Choose time period    %{WAIT_MEDIUM}

Check the location step summary shows URNs and campus codes
    user checks previous table tool step contains    2    School    Test College One (130801)
    user checks previous table tool step contains    2    School    Test College Three (130803)
    user checks previous table tool step contains    2    School    North Campus (C0471802)
    user checks previous table tool step contains    2    School    Unassigned students (S0471800)

Select time period
    user chooses select option    id:timePeriodForm-start    2023
    user chooses select option    id:timePeriodForm-end    2024
    user clicks element    id:timePeriodForm-submit
    user waits until table tool wizard step is available    4    Choose your filters    %{WAIT_MEDIUM}
    user checks indicator checkbox is checked    Admission Numbers

Create table
    user clicks element    id:filtersForm-submit
    user waits until results table appears    %{WAIT_LONG}
    user waits until element contains    testid:dataTableCaption    Admission Numbers

Validate the campus results are grouped under their school
    user checks results table row contains    Test College One    515
    user checks results table row contains    Test College One    1,015
    user checks results table row contains    North Campus    122
    user checks results table row contains    North Campus    222
    user checks results table row contains    Unassigned students    123
    user checks results table row contains    Unassigned students    223

    # The campuses are grouped under their school's name
    user checks page contains element    xpath://table//th[contains(., "Test College Three")]


*** Keywords ***
user clicks campus checkbox
    [Arguments]    ${school}    ${campus}
    ${checkbox}=    set variable
    ...    xpath://*[@data-testid="${school} campuses"]//label[text()="${campus}"]/../input[@type="checkbox"]
    user scrolls to element    ${checkbox}
    user clicks element    ${checkbox}

user checks campus checkbox is not checked
    [Arguments]    ${school}    ${campus}
    user checks checkbox input is not checked
    ...    xpath://*[@data-testid="${school} campuses"]//label[text()="${campus}"]/../input[@type="checkbox"]

user checks element contains button containing text
    [Arguments]    ${element}    ${text}
    user waits until parent contains element    ${element}    xpath:.//button[contains(., "${text}")]

user checks element does not contain button containing text
    [Arguments]    ${element}    ${text}
    user waits until parent does not contain element    ${element}    xpath:.//button[contains(., "${text}")]

user checks results table row contains
    [Arguments]    ${heading}    ${value}
    user checks page contains element
    ...    xpath://table//tbody/tr[th[contains(., "${heading}")]]/td[contains(., "${value}")]
