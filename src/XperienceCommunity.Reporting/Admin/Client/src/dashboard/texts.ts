import { getI18n } from "react-i18next";

let current: string | undefined;

/**
 * Remembers the culture dates and numbers are written in; every page template sets it before it draws.
 * @param culture The culture the user chose for the admin.
 */
export const setCulture = (culture: string) => {
  current = culture;
};

/** Gives the culture dates and numbers are written in; the browser's until a page has set one. */
export const culture = () => current;

/**
 * The full key of one of the library's texts.
 * @param key Its key in ReportingClientResources.resx, without the library's prefix.
 * @returns The key as the admin's i18n library knows it.
 */
export const keyOf = (key: string) => `xperiencecommunity.reporting.${key}`;

/**
 * Gives one of the library's texts in the user's language, from the i18n library the admin starts with the registered resource files.
 * Call it while drawing, not while a module loads, because the texts aren't there yet.
 * @param key Its key in ReportingClientResources.resx, without the library's prefix.
 * @param values The values of its {{placeholders}}; a count also picks the singular or plural text.
 * @returns The text.
 */
export const text = (key: string, values: Readonly<Record<string, string | number | undefined>> = {}): string =>
  // React escapes what it draws, so names with an ampersand must not be escaped here too.
  getI18n().t(keyOf(key), { ...values, interpolation: { escapeValue: false } });
