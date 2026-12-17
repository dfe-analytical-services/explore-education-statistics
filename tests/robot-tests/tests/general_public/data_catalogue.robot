*** Settings ***
Resource            ../libs/public-common.robot
Resource            ../seed_data/seed_data_theme_1_constants.robot

Suite Setup         user opens the browser
Suite Teardown      user closes the browser
Test Setup          fail test fast if required

Force Tags          GeneralPublic    Dev    PreProd


*** Test Cases ***
Navigate to data sets search
    user navigates to data catalogue page on public frontend
    user checks page contains link with text and url
    ...    Statistical releases
    ...    /find-statistics
    ...    css:nav[aria-label="Search mode"]

Validate combined search data filters
    user waits until h2 is visible    Filter and sort
    user checks page contains button    Published by
    user checks page contains button    Theme
    user checks page contains button    Geographic level
    user checks page contains button    Show latest or all releases
    user checks page contains button    Release types
    user checks page contains button    API data sets
    user clicks button    Show latest or all releases    id:filters-form-showLatest-group
    user checks radio is checked    Show latest releases only
    user checks page contains radio    Show all releases
    user clicks button    Sort by    id:filters-form-sortBy-group
    user checks radio is checked    Newest
    user checks page contains radio    Oldest
    user checks page contains radio    A to Z

Search indexed data sets
    user enters text into element    id:search    pupil absence
    user clicks button    Search
    user waits until page contains button    pupil absence
    user waits until page finishes loading
    user checks page does not contain    Cannot load data sets
    user waits until page contains element    css:#searchResults > li
    user checks page contains element    testid:data-set-file-list

Filter data sets by theme
    user clicks button    Theme    id:filters-form-theme-group
    user clicks checkbox    ${PUPILS_AND_SCHOOLS_THEME_TITLE}
    user waits until page contains element
    ...    xpath://button[@data-testid="filter-reset" and contains(., "${PUPILS_AND_SCHOOLS_THEME_TITLE}")]
    user checks checkbox is checked    ${PUPILS_AND_SCHOOLS_THEME_TITLE}
    user waits until page finishes loading
    user checks url contains    themeId=
    user checks page does not contain    Cannot load data sets

Show all releases
    user clicks radio    Show all releases
    user waits until page contains button    Releases:all
    user waits until url contains    latestOnly=false

Clear all filters
    user clicks button    Clear all filters
    user waits until page does not contain button    pupil absence
    user waits until page does not contain element
    ...    xpath://button[@data-testid="filter-reset" and contains(., "${PUPILS_AND_SCHOOLS_THEME_TITLE}")]
    user checks checkbox is not checked    ${PUPILS_AND_SCHOOLS_THEME_TITLE}
    user waits until page does not contain button    Releases:all
    user checks radio is checked    Show latest releases only
    user waits until page finishes loading
    user checks page contains element    css:#searchResults > li

Switch to the statistical releases tab
    user clicks link containing text    Statistical releases    css:nav[aria-label="Search mode"]
    user waits until url contains    /find-statistics
    user waits until element contains
    ...    css:nav[aria-label="Search mode"] a[aria-current="page"]
    ...    Statistical releases
    user waits until h1 is visible    Explore our education statistics
    user checks page does not contain button    Geographic level
