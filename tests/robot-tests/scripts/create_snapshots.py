import argparse
import base64
import json
import math
import os
import sys
from pathlib import Path

ROBOT_TESTS_DIRECTORY = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROBOT_TESTS_DIRECTORY))

import requests  # noqa: E402
from bs4 import BeautifulSoup  # noqa: E402
from selenium import webdriver  # noqa: E402
from selenium.common import NoSuchElementException  # noqa: E402
from selenium.webdriver.chrome.options import Options  # noqa: E402
from selenium.webdriver.common.by import By  # noqa: E402
from selenium.webdriver.support.ui import Select, WebDriverWait  # noqa: E402
from tests.libs.snapshot_notification import snapshot_process_failed, snapshots_do_not_match  # noqa: E402
from tests.libs.snapshot_notifier import SnapshotNotifier  # noqa: E402

"""
Script to check find statistics, table tool, methodologies and data catalogue snapshots.
By default, the script will run against production

Usage: pipenv run python scripts/create_snapshots.py
Optional flags:
  * --basic-auth-user "username" --basic-auth-pass "password"
  * --public-url "public URL"
  * --validate
  * --ci
  * --teams-webhook-url "teams webhook URL"
"""


class SnapshotService:
    requests.sessions.HTTPAdapter(pool_connections=50, pool_maxsize=50, max_retries=3)

    def __init__(self, public_url: str, notifier: SnapshotNotifier):
        self.session = requests.Session()
        self.public_url = public_url
        self.notifier = notifier
        self.timeout = 10
        self.page_size = 10
        self.snapshots = [
            "data_catalogue_snapshot.json",
            "find_statistics_snapshot.json",
            "methodologies_snapshot.json",
            "table_tool_snapshot.json",
        ]

    def _gets_parsed_html_from_page(self, url: str) -> BeautifulSoup:
        response = self.session.get(url, stream=True)
        assert response.status_code == 200, f"Failed to get page: {url}. Status code: {response.status_code}"
        return BeautifulSoup(response.text, "html.parser")

    def _get_create_snapshot_func(self, name: str):
        switcher = {
            "data_catalogue_snapshot.json": self._create_data_catalogue_snapshot,
            "find_statistics_snapshot.json": self._create_find_statistics_snapshot,
            "methodologies_snapshot.json": self._create_methodologies_snapshot,
            "table_tool_snapshot.json": self._create_table_tool_snapshot,
        }

        result = switcher.get(name)

        if result is None:
            raise Exception(f"Invalid snapshot name: {name}")

        return result

    def _validate_snapshot(self, name: str) -> bool:
        print(f"Validating snapshot: {name}")
        create_snapshot_func = self._get_create_snapshot_func(name)
        path_to_file = os.path.join(os.getcwd(), "tests/snapshots", name)

        try:
            with open(path_to_file, "r") as file:
                snapshot = file.read()
        except FileNotFoundError:
            return False

        return snapshot == create_snapshot_func()

    def _write_snapshot_to_file(self, name: str) -> None:
        create_snapshot_func = self._get_create_snapshot_func(name)
        snapshot = create_snapshot_func()

        path = "tests/snapshots"
        if not os.path.exists(path):
            os.makedirs(path)

        path_to_file = os.path.join(os.getcwd(), path, name)

        with open(path_to_file, "w") as file:
            file.write(snapshot)
            file.close()

    def _get_publications_on_page(self) -> list[dict]:
        publications = []

        for publication in driver.find_elements(By.XPATH, "//*[@data-testid='publicationsList']/li"):
            publication_title = publication.find_element(By.CSS_SELECTOR, "h3").text

            try:
                publication_summary = publication.find_element(By.CSS_SELECTOR, "p").text
            except NoSuchElementException:
                publication_summary = ""

            release_type = publication.find_element(By.XPATH, "./dl//dd[@data-testid='Release type-value']").text

            theme = publication.find_element(By.XPATH, "./dl//dd[@data-testid='Theme-value']").text

            published = publication.find_element(By.XPATH, "./dl//dd[@data-testid='Published-value']").text

            publications.append(
                {
                    "publication_title": publication_title,
                    "publication_summary": publication_summary,
                    "release_type": release_type,
                    "published": published,
                    "theme": theme,
                }
            )

        return publications

    def _wait_for_publications_list(self, page: int) -> None:
        WebDriverWait(driver, self.timeout).until(
            lambda driver: driver.find_element(By.XPATH, "//*[@data-testid='publicationsList']"),
            message=f"Failed to find publications list on page {page}",
        )

    def _create_find_statistics_snapshot(self) -> str:
        driver.get(f"{self.public_url}/find-statistics")

        # TODO EES-8008: remove the legacy branch once combined search is live on the target environment.
        is_legacy_page = len(driver.find_elements(By.XPATH, '//select[@id="filters-form-sortBy"]')) > 0

        if not is_legacy_page:
            return self._create_combined_search_find_statistics_snapshot()

        total_results = driver.find_element(By.XPATH, "//*[@data-testid='total-results']").text.split(" ")[0]

        total_pages = math.ceil(int(total_results) / self.page_size)

        # A-Z sort in order to get all the publications
        Select(driver.find_element(By.XPATH, '//select[@id="filters-form-sortBy"]')).select_by_value("title")
        driver.find_element(By.CSS_SELECTOR, "body").click()
        publications = []

        for page in range(total_pages):
            print(f"Adding page {page + 1} of {total_pages} to find statistics snapshot")

            WebDriverWait(driver, self.timeout).until(
                lambda driver: driver.find_element(By.CSS_SELECTOR, "form[id='filters-form']"),
                message=f"Failed to find filters form on page {page + 1}",
            )

            self._wait_for_publications_list(page + 1)

            publications.extend(self._get_publications_on_page())

            try:
                driver.execute_script("window.scrollTo(0, document.body.scrollHeight);")
                driver.find_element(By.XPATH, "//*[@data-testid='pagination-next']").click()
            except NoSuchElementException:
                break
        return json.dumps(publications, sort_keys=True, indent=2)

    def _create_combined_search_find_statistics_snapshot(self) -> str:
        # The combined search page is server-rendered from its query string, so
        # parse each page's HTML (A-Z sort, to get all the publications) rather
        # than reading the browser's DOM, which the client re-renders as it loads.
        publications = []
        page = 1
        total_pages = 1

        while page <= total_pages:
            parsed_html = self._gets_parsed_html_from_page(
                f"{self.public_url}/find-statistics?sortBy=title&page={page}"
            )

            if page == 1:
                total_results = self._get_html_text(parsed_html.select_one("[data-testid='total-results']"))
                total_pages = math.ceil(int(total_results.split(" ")[0]) / self.page_size)

                # With no results the page shows an empty-state message instead
                # of the publications list
                if total_pages == 0:
                    break

            print(f"Adding page {page} of {total_pages} to find statistics snapshot")

            publications_list = parsed_html.select_one("[data-testid='publicationsList']")

            assert publications_list is not None, f"Failed to find publications list on page {page}"

            for publication in publications_list.find_all("li", recursive=False):
                summary = publication.select_one("p")

                publications.append(
                    {
                        "publication_title": self._get_html_text(publication.select_one("h3")),
                        "publication_summary": self._get_html_text(summary) if summary else "",
                        "release_type": self._get_html_text(
                            publication.select_one("dl dd[data-testid='Release type-value']")
                        ),
                        "published": self._get_html_text(
                            publication.select_one("dl dd[data-testid='Published-value']")
                        ),
                        "theme": self._get_html_text(publication.select_one("dl dd[data-testid='Theme-value']")),
                    }
                )

            page += 1

        return json.dumps(publications, sort_keys=True, indent=2)

    @staticmethod
    def _get_html_text(element) -> str:
        return " ".join(element.get_text().split())

    def _create_table_tool_snapshot(self) -> str:
        driver.get(f"{self.public_url}/data-tables")

        theme_labels = driver.find_elements(By.CSS_SELECTOR, 'label[for^="publicationForm-themeId-"]')

        themes = []

        for theme_label in theme_labels:
            theme_label.click()
            theme = {"theme_heading": theme_label.text, "publications": []}

            publication_labels = driver.find_elements(By.CSS_SELECTOR, 'label[for^="publicationForm-publicationId-"]')

            for publication_label in publication_labels:
                theme["publications"].append(publication_label.text)

            themes.append(theme)

        return json.dumps(themes, sort_keys=True, indent=2)

    def _create_data_catalogue_snapshot(self) -> str:
        driver.get(f"{self.public_url}/data-catalogue")

        # TODO EES-8008: remove the legacy branch once combined search is live on the target environment.
        is_legacy_page = len(driver.find_elements(By.XPATH, '//select[@id="filters-form-theme"]')) > 0

        if not is_legacy_page:
            # Read the total from the server-rendered HTML, as the browser's DOM is
            # re-rendered by the client as it loads.
            parsed_html = self._gets_parsed_html_from_page(f"{self.public_url}/data-catalogue")
            num_datasets = self._get_html_text(parsed_html.select_one("[data-testid='total-results']"))

            result = {
                "num_datasets": num_datasets,
                "themes": self._get_combined_search_data_catalogue_themes(),
            }
            return json.dumps(result, sort_keys=True, indent=2)

        num_datasets = driver.find_element(By.XPATH, '//*[@data-testid="total-results"]').text

        result = {"num_datasets": num_datasets, "themes": []}

        theme_select = Select(driver.find_element(By.XPATH, '//select[@id="filters-form-theme"]'))
        theme_list = []
        for theme_option in theme_select.options:
            theme_option.click()

            publication_select = Select(driver.find_element(By.XPATH, '//select[@id="filters-form-publication"]'))
            publication_labels = [option.text for option in publication_select.options]

            theme = {"theme_heading": theme_option.text, "publications": publication_labels}
            theme_list.append(theme)

        result["themes"] = theme_list

        return json.dumps(result, sort_keys=True, indent=2)

    def _get_combined_search_data_catalogue_themes(self) -> list[dict]:
        group_selector = "[data-testid='themes-and-releases-filter-group']"

        # The filter toggles only work once the page has hydrated, which is when
        # the expandable filter group buttons are rendered.
        WebDriverWait(driver, self.timeout).until(
            lambda driver: driver.find_element(By.CSS_SELECTOR, "[data-testid='expandable-filter-group-button']"),
            message="Failed to find data catalogue filters",
        )

        # Each theme's publications are only rendered once its 'Show N statistical
        # releases' button is clicked. The buttons sit in a collapsed filter group,
        # so click them with JavaScript rather than as a user would.
        driver.execute_script(
            """
            const group = document.querySelector(arguments[0]);
            group.querySelectorAll('button').forEach(button => {
              if (button.textContent.trim().startsWith('Show ')) {
                button.click();
              }
            });
            """,
            group_selector,
        )

        WebDriverWait(driver, self.timeout).until(
            lambda driver: driver.execute_script(
                """
                const group = document.querySelector(arguments[0]);
                return Array.from(group.querySelectorAll('button')).every(
                  button => !button.textContent.trim().startsWith('Show '),
                );
                """,
                group_selector,
            ),
            message="Failed to show the publications for every data catalogue theme",
        )

        return driver.execute_script(
            """
            const group = document.querySelector(arguments[0]);
            const getLabel = input =>
              group.querySelector(`label[for="${input.id}"]`).textContent.trim();

            return Array.from(group.querySelectorAll('input[name="themeId"]')).map(
              themeInput => {
                const themeContainer = themeInput.closest('.govuk-checkboxes__item').parentElement;

                return {
                  theme_heading: getLabel(themeInput),
                  publications: Array.from(
                    themeContainer.querySelectorAll('input[name="publicationId"]'),
                  ).map(getLabel),
                };
              },
            );
            """,
            group_selector,
        )

    def _create_methodologies_snapshot(self) -> str:
        parsed_html = self._gets_parsed_html_from_page(f"{self.public_url}/methodology")

        methodologies_accordion = parsed_html.find(id="themes")

        if methodologies_accordion is None:
            return "[]"

        theme_sections = methodologies_accordion.select('[data-testid="accordionSection"]') or []

        themes = []

        for theme_index, theme_html in enumerate(theme_sections):
            theme = {
                "theme_heading": theme_html.select_one(f"[data-testid='accordionSection-heading']").string,
                "methodologies": [],
            }

            methodologies = theme_html.select(f"li") or []

            for methodology_heading in methodologies:
                theme["methodologies"].append(methodology_heading.string)

            themes.append(theme)
        return json.dumps(themes, sort_keys=True, indent=2)

    def validate_snapshots(self) -> None:
        failed = False

        for name in self.snapshots:
            if self._validate_snapshot(name):
                print(f"Snapshot {name} matches for {self.public_url}")
            else:
                print(f"Snapshot {name} does not match for {self.public_url}")
                failed = True

        if failed:
            # At least one snapshot did not match, so notify the reporting channels
            print("Snapshot script complete. Snapshots do not match")
            self.notifier.send(snapshots_do_not_match())
        else:
            print("Snapshot script complete. No differences found.")

    def write_snapshots_to_file(self) -> None:
        for name in self.snapshots:
            self._write_snapshot_to_file(name)


if __name__ == "__main__":
    # Replaced once the arguments have been parsed. Until then there is nowhere to
    # send alerts, so this discards them rather than masking the original failure.
    notifier = SnapshotNotifier()

    def send_alert(message: str) -> None:
        notifier.send(snapshot_process_failed(message))

    try:
        from get_webdriver import get_webdriver

        ap = argparse.ArgumentParser(
            prog=f"pipenv run python {os.path.basename(__file__)}",
            description="To create snapshots of specific public frontend pages",
        )

        ap.add_argument(
            "--public-url",
            dest="public_url",
            default="https://explore-education-statistics.service.gov.uk",
            nargs="?",
            help="URL of public frontend you wish to create snapshots for",
            type=str,
            required=False,
        )

        ap.add_argument(
            "--basic-auth-user",
            dest="basic_auth_user",
            help="Username for basic auth",
            type=str,
            required=False,
        )

        ap.add_argument(
            "--basic-auth-pass",
            dest="basic_auth_password",
            help="Password for basic auth",
            type=str,
            required=False,
        )

        group = ap.add_mutually_exclusive_group(required=True)
        group.add_argument(
            "--validate",
            dest="validate",
            action="store_true",
            help="Compares the latest snapshots to the existing versions and does not write any snapshot files",
            required=False,
        )
        group.add_argument(
            "--ci",
            dest="ci",
            action="store_true",
            help="Signifies that the test is running in a CI environment, which will make the test validate snapshots and write any snapshot files which have changed",
            required=False,
        )

        ap.add_argument(
            "--teams-webhook-url",
            dest="teams_webhook_url",
            default=None,
            help="URL for Teams webhook to send notifications when snapshot differences are found during validation",
            type=str,
            required=False,
        )

        ap.add_argument(
            "-v",
            "--visual",
            dest="visual",
            action="store_true",
            help="display browser window that the tests run in",
            required=False,
        )

        args = ap.parse_args()

        notifier = SnapshotNotifier(teams_webhook_url=args.teams_webhook_url)

        assert os.path.basename(os.getcwd()) == "robot-tests", "Must run from the robot-tests directory!"

        chrome_options = Options()

        if not args.visual:
            chrome_options.add_argument("--headless")

        get_webdriver()

        driver = webdriver.Chrome(options=chrome_options)

        if args.basic_auth_user and args.basic_auth_password:
            driver.execute_cdp_cmd("Network.enable", {})
            token = base64.b64encode(f"{args.basic_auth_user}:{args.basic_auth_password}".encode())
            driver.execute_cdp_cmd(
                "Network.setExtraHTTPHeaders", {"headers": {"Authorization": f"Basic {token.decode()}"}}
            )

        snapshot_service = SnapshotService(public_url=args.public_url, notifier=notifier)

        if args.basic_auth_user and args.basic_auth_password:
            snapshot_service.session.auth = (args.basic_auth_user, args.basic_auth_password)

        if args.ci:
            snapshot_service.validate_snapshots()
            snapshot_service.write_snapshots_to_file()

        if args.validate:
            snapshot_service.validate_snapshots()

        driver.quit()
    except Exception as ex:
        message = ""

        if hasattr(ex, "message"):
            message = ex.message
        elif hasattr(ex, "msg"):
            message = ex.msg
        else:
            message = ex

        send_alert(message)
        raise
