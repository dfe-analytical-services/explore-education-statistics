CREATE SEQUENCE data_seq INCREMENT BY 1 MINVALUE 1 MAXVALUE 9223372036854775807 START 17 NO CYCLE;;
CREATE TABLE "data"(id UINTEGER PRIMARY KEY, time_period_id INTEGER NOT NULL, geographic_level VARCHAR NOT NULL, locations_camp_id INTEGER NOT NULL, locations_nat_id INTEGER NOT NULL, locations_sch_id INTEGER NOT NULL, school_type INTEGER NOT NULL, admission_numbers VARCHAR NOT NULL);;
CREATE TABLE filter_options(id INTEGER PRIMARY KEY, "label" VARCHAR, public_id VARCHAR, filter_id VARCHAR, filter_column VARCHAR);;
CREATE TABLE indicators(id VARCHAR PRIMARY KEY, "column" VARCHAR, "label" VARCHAR, unit VARCHAR, decimal_places TINYINT);;
CREATE TABLE location_options(id INTEGER PRIMARY KEY, "label" VARCHAR, "level" VARCHAR, public_id VARCHAR, code VARCHAR, old_code VARCHAR, urn VARCHAR, laestab VARCHAR, ukprn VARCHAR);;
CREATE TABLE time_periods(id INTEGER PRIMARY KEY, period VARCHAR, identifier VARCHAR);;

