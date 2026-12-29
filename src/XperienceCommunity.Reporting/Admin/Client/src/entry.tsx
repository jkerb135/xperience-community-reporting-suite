import { withPageErrorBoundary } from "./PageErrorBoundary.tsx";
import { DashboardTemplate as Dashboard } from "./dashboard/DashboardTemplate.tsx";
import { TileFiltersFormComponent as TileFilters } from "./dashboard/TileFiltersFormComponent.tsx";
import { TestTrafficTemplate as TestTraffic } from "./testTraffic/TestTrafficTemplate.tsx";
import { SubscriptionsTemplate as Subscriptions } from "./dashboard/SubscriptionsTemplate.tsx";

// Page templates the admin renders by export name; each is guarded so a render error shows an alert, not a blank page.
export const DashboardTemplate = withPageErrorBoundary(Dashboard);
export const SubscriptionsTemplate = withPageErrorBoundary(Subscriptions);
export const TestTrafficTemplate = withPageErrorBoundary(TestTraffic);

// A form field the admin renders by export name, in the tile properties.
export const TileFiltersFormComponent = TileFilters;
