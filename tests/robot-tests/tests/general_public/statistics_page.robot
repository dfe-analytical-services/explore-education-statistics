*** Settings ***
Resource            ../libs/public-common.robot

Suite Setup         user opens the browser
Suite Teardown      user closes the browser
Test Setup          fail test fast if required

Force Tags          GeneralPublic    Dev    PreProd    Prod


*** Test Cases ***
Navigate to statistical releases search
    user navigates to public find statistics page
    user checks page contains link with text and url
    ...    Data sets
    ...    /data-catalogue
    ...    css:nav[aria-label="Search mode"]

Validate help and related information
    user waits until h2 is visible    Help and related information
    user checks page contains button    What are statistical releases?
    user checks page contains button    What are data sets?
    user checks page contains link with text and url    Glossary    /glossary

Validate combined search filters and sort controls
    user waits until h2 is visible    Filter and sort
    user checks page contains button    Published by
    user checks page contains button    Theme
    user checks page contains button    Release types
    user clicks button    Theme    id:filters-form-theme-group
    user checks page contains element    css:input[name="themeId"][type="checkbox"]
    user clicks button    Release types    id:filters-form-release-type-group
    user checks page contains element    css:input[name="releaseType"][type="checkbox"]
    user clicks button    Sort by    id:filters-form-sortBy-group
    user checks radio is checked    Newest
    user checks page contains radio    Oldest
    user checks page contains radio    A to Z
    user checks page does not contain button    Geographic level
    user checks page does not contain button    Show latest or all releases

Search indexed statistical releases
    user enters text into element    id:search    pupil absence
    user clicks button    Search
    user waits until page contains button    pupil absence
    user waits until page finishes loading
    user checks page does not contain    Cannot load releases
    user waits until page contains element    css:#searchResults > li
    user checks page contains radio    Relevance
    user checks radio is checked    Relevance

Validate search is reset by removing the search filter
    user clicks button    pupil absence
    user waits until page does not contain button    pupil absence
    user waits until page finishes loading
    user checks page contains element    testid:publicationsList
    user checks radio is checked    Newest

Switch to the data sets tab
    user clicks link containing text    Data sets    css:nav[aria-label="Search mode"]
    user waits until url contains    /data-catalogue
    user waits until element contains
    ...    css:nav[aria-label="Search mode"] a[aria-current="page"]
    ...    Data sets
    user waits until h1 is visible    Explore our education statistics
    user checks page contains button    Geographic level
