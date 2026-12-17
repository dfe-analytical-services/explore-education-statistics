*** Settings ***
Resource    ./common.robot
Library     public-utilities.py


*** Keywords ***
user navigates to public release page
    [Arguments]    ${public_release_url}    ${publication_name}    ${release_name}=${EMPTY}
    user navigates to    ${public_release_url}
    user waits until h1 is visible    ${publication_name}
    IF    "${release_name}" != ""
        user waits until page contains title caption    ${release_name}
    END

user navigates to public find statistics page
    environment variable should be set    PUBLIC_URL
    user navigates to    %{PUBLIC_URL}/find-statistics
    user waits until h1 is visible    Explore our education statistics
    user waits until element contains
    ...    css:nav[aria-label="Search mode"] a[aria-current="page"]
    ...    Statistical releases

user navigates to data tables page on public frontend
    environment variable should be set    PUBLIC_URL
    user navigates to    %{PUBLIC_URL}/data-tables
    user waits until h1 is visible    Create your own tables

user navigates to data catalogue page on public frontend
    environment variable should be set    PUBLIC_URL
    user navigates to    %{PUBLIC_URL}/data-catalogue
    user waits until h1 is visible    Explore our education statistics
    user waits until element contains
    ...    css:nav[aria-label="Search mode"] a[aria-current="page"]
    ...    Data sets

user navigates to public methodologies page
    environment variable should be set    PUBLIC_URL
    user navigates to    %{PUBLIC_URL}/methodology
    user waits until h1 is visible    Methodologies
    user waits until page contains    Browse to find out about the methodology behind specific

user checks methodology note
    [Arguments]    ${number}    ${displayDate}    ${content}
    user waits until element contains    css:#methodologyNotes li:nth-of-type(${number}) time    ${displayDate}
    user waits until element contains    css:#methodologyNotes li:nth-of-type(${number}) p    ${content}

user checks related information panel is visible
    user waits until page contains element    xpath://h2[text()='Related information']

user goes to explore and download data and navigates to data set details page
    [Arguments]    ${data_set_name}
    user clicks link    Explore and download data
    user waits until h2 is visible    Explore data used in this release
    user clicks data set information page link for data set    ${data_set_name}

user navigates to data set page from public release page
    [Arguments]    ${release_url}    ${publication_name}    ${release_name}    ${data_set_name}
    user navigates to public release page    ${release_url}    ${publication_name}    ${release_name}
    user goes to explore and download data and navigates to data set details page    ${data_set_name}

user checks data set page shows API data set version
    [Arguments]    ${version}
    user waits until element is visible
    ...    xpath://dd[@data-testid='API data set version-value' and contains(., '${version}')]

user clicks data set information page link for data set
    [Documentation]    Expects to be on a release's 'Explore and download data' page.
    [Arguments]    ${data_set_name}
    user opens data set details for data set    ${data_set_name}
    ${data_set_xpath}=    get release data list item xpath for data set    ${data_set_name}
    ${link_xpath}=    Set Variable
    ...    ${data_set_xpath}//a[starts-with(normalize-space(.), "Data set information page")]
    user waits until element is visible    xpath:${link_xpath}
    user clicks element    xpath:${link_xpath}
    user waits until h1 is visible    ${data_set_name}

get release data list item xpath for data set
    [Arguments]    ${data_set_name}
    RETURN
    ...    //article//li[@data-testid="release-data-list-item"][.//h4[normalize-space()="${data_set_name}"]]

user opens data set details for data set
    [Arguments]    ${data_set_name}
    ${data_set_xpath}=    get release data list item xpath for data set    ${data_set_name}

    # Wait for data set to exist
    Wait Until Element Is Visible    xpath=${data_set_xpath}

    # Retry until expanded, in case the first click lands before the page has hydrated
    Wait Until Keyword Succeeds    %{WAIT_SMALL}    1 sec
    ...    user expands data set details if collapsed    ${data_set_xpath}

user expands data set details if collapsed
    [Arguments]    ${data_set_xpath}
    # Target the 'Show more details' / 'Hide details' toggle specifically, as the
    # 'Show N more indicators/filters' buttons inside the details also use aria-expanded
    ${toggle_xpath}=    Set Variable
    ...    ${data_set_xpath}//button[contains(., "Show more details") or contains(., "Hide details")]
    ${expanded}=    Get Element Attribute    xpath=${toggle_xpath}    aria-expanded
    IF    "${expanded}" != "true"
        Click Element    xpath=${toggle_xpath}
    END
    Element Attribute Value Should Be    xpath=${toggle_xpath}    aria-expanded    true

user checks main links for page 'Explore and download data' are present
    [Arguments]    @{expected_card_link_texts}
    ${explore_data_used_in_this_release_section_xpath}=    Set Variable
    ...    //section[@data-testid="explore-section"]

    # Verify the 'Download all data (ZIP)' link is present
    ${download_all_data_zip_link_xpath}=    Set Variable
    ...    ${explore_data_used_in_this_release_section_xpath}//a[text()="Download all data (ZIP)"]
    Page Should Contain Element
    ...    xpath=${download_all_data_zip_link_xpath}
    ...    Page is missing "${download_all_data_zip_link_xpath}" link

    # Verify that all expected links are present in the 'More options' cards grid
    FOR    ${link_text}    IN    @{expected_card_link_texts}
        ${link_xpath}=    Set Variable
        ...    ${explore_data_used_in_this_release_section_xpath}//ul[@data-testid="links-grid"]//a[text()="${link_text}"]
        Page Should Contain Element
        ...    xpath=${link_xpath}
        ...    Page is missing "${link_xpath}" link
    END

User checks page 'Explore and download data' data set available properties
    [Arguments]    ${data_set_name}
    ...    ${geographical_levels}
    ...    ${expected_row_count}
    ...    ${expected_time_period}
    ...    ${publication_title}
    ...    ${expected_data_guidance}=${data_set_name} data guidance content
    ...    ${indicators}=${EMPTY}
    ...    ${filters}=${EMPTY}
    ...    ${api_data_set_id}=${EMPTY}
    ...    ${is_public_site}=True

    ${dataset_xpath}=    Set Variable
    ...    //article//li[@data-testid="release-data-list-item"][.//h4[normalize-space()="${data_set_name}"]]

    # Wait for dataset to exist
    Wait Until Element Is Visible    xpath=${dataset_xpath}

    # Expand accordion if collapsed
    ${toggle_xpath}=    Set Variable
    ...    ${dataset_xpath}//button[@aria-expanded="false"]

    Run Keyword And Ignore Error
    ...    Click Element    xpath=${toggle_xpath}

    # Assert "Number of rows" dt exists
    Page Should Contain Element
    ...    xpath=${dataset_xpath}//dt[normalize-space(.)="Number of rows"]
    ...    Dataset "${data_set_name}" is missing "Number of rows" label

    # Assert geographic levels
    Page Should Contain Element
    ...    xpath=${dataset_xpath}//p[contains(normalize-space(.), "${geographical_levels}")]
    ...    Dataset "${data_set_name}" has incorrect geographical levels

    ${indicators}=    Normalise To List    ${indicators}
    ${filters}=    Normalise To List    ${filters}
    IF    ${indicators}
        # Assert indicators label exists
        Page Should Contain Element
        ...    xpath=${dataset_xpath}//dt[normalize-space(.)="Indicators"]
        ...    Dataset "${data_set_name}" is missing "Indicators" label

        # If indicators provided, assert each indicator exists in the list
        FOR    ${indicator}    IN    @{indicators}
            Page Should Contain Element
            ...    xpath=${dataset_xpath}//div[@data-testid="Indicators"]//li[normalize-space(.)="${indicator}"]
            ...    Dataset "${data_set_name}" is missing indicator "${indicator}"
        END
    END

    IF    ${filters}
        # Assert filters label exists
        Page Should Contain Element
        ...    xpath=${dataset_xpath}//dt[normalize-space(.)="Filters"]
        ...    Dataset "${data_set_name}" is missing "Filters" label

        # If filters provided, assert each filter exists in the list
        FOR    ${filter}    IN    @{filters}
            Page Should Contain Element
            ...    xpath=${dataset_xpath}//div[@data-testid="Filters"]//li[normalize-space(.)="${filter}"]
            ...    Dataset "${data_set_name}" is missing filter "${filter}"
        END
    END

    IF    "${api_data_set_id}" != "${EMPTY}"
        # Assert API ID label exists
        Page Should Contain Element
        ...    xpath=${dataset_xpath}//dt[normalize-space(.)="API data set ID"]
        ...    Dataset "${data_set_name}" is missing "API data set ID" label

        # Assert API ID value is correct
        Page Should Contain Element
        ...    xpath=${dataset_xpath}//dt[normalize-space(.)="API data set ID"]/following-sibling::dd[normalize-space(.)="${api_data_set_id}"]
        ...    Dataset "${data_set_name}" has incorrect API ID value

        Page Should Contain Element
        ...    xpath=${dataset_xpath}//strong[contains(normalize-space(.), "Available by API")]
        ...    Dataset "${data_set_name}" is missing "Available by API" tag
    END

    # Assert dd value for "Number of rows"
    Page Should Contain Element
    ...    xpath=${dataset_xpath}//dt[normalize-space(.)="Number of rows"]/following-sibling::dd[normalize-space(.)="${expected_row_count}"]
    ...    Dataset "${data_set_name}" has incorrect Number of rows

    # Assert dd value for "Time period"
    Page Should Contain Element
    ...    xpath=${dataset_xpath}//dt[normalize-space(.)="Time period"]/following-sibling::dd[normalize-space(.)="${expected_time_period}"]
    ...    Dataset "${data_set_name}" has incorrect Time period

    # Verify data guidance content
    Page Should Contain Element
    ...    xpath=${dataset_xpath}//p[contains(normalize-space(.), "${expected_data_guidance}")]
    ...    Dataset "${data_set_name}" is missing the data guidance content text

    # Verify Download (ZIP) button
    Page Should Contain Element
    ...    xpath=${dataset_xpath}//button[contains(normalize-space(.), "Download")]
    ...    Dataset "${data_set_name}" is missing the "Download (ZIP)" button

    IF    "${is_public_site}" == "True"
        # Verify Data set information page link
        Page Should Contain Element
        ...    xpath=${dataset_xpath}//a[contains(normalize-space(.), "Data set information page")]
        ...    Dataset "${data_set_name}" is missing the "Data set information page" link

        # Verify Create table link
        Page Should Contain Element
        ...    xpath=${dataset_xpath}//a[contains(normalize-space(.), "Create table")]
        ...    Dataset "${data_set_name}" is missing the "Create table" link

        user clicks element    xpath=${dataset_xpath}//a[contains(normalize-space(.), "Create table")]
        user waits until h1 is visible    Create your own tables    %{WAIT_MEDIUM}
        user waits until page finishes loading

        user waits until table tool wizard step is available    2    Select a data set
        user checks previous table tool step contains    1    Publication    ${publication_title}
    END

user checks 'On this page section' for this tab contains
    [Arguments]    @{expected_link_texts}
    FOR    ${link_text}    IN    @{expected_link_texts}
        ${button_xpath}=    Set Variable
        ...    //h2[normalize-space(.)='On this page']/parent::div//a[text()="${link_text}"]
        wait until page contains element
        ...    xpath=${button_xpath}
        ...    timeout=${timeout}
        ...    error=Page is missing "${button_xpath}" button
    END
