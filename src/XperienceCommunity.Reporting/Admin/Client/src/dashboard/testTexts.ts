import { readFileSync } from "node:fs";
import i18next from "i18next";
import { initReactI18next } from "react-i18next";

const resx = readFileSync(new URL("../../../../Localization/ReportingClientResources.resx", import.meta.url), "utf8");
const plain = (value: string) => value.replaceAll("&lt;", "<").replaceAll("&gt;", ">").replaceAll("&amp;", "&");

/** Starts the i18n library with the English resource file, as the admin does; import this module in a test that checks a text. */
await i18next.use(initReactI18next).init({
  lng: "en-US",
  resources: { "en-US": { translation: Object.fromEntries([...resx.matchAll(/<data name="([^"]+)"[^>]*>\s*<value>([^<]*)<\/value>/g)].map(([, key, value]) => [key, plain(value!)])) } },
});
