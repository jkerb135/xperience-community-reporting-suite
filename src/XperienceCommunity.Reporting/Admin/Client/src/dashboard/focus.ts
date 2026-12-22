/** A callback ref that focuses a panel's content once, when it mounts; stable because it is module-level. */
export const focusOnMount = (element: HTMLElement | null) => element?.focus();
