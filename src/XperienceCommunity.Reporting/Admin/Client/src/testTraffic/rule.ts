/** Whether any or all of the parts of a rule or a group must match. */
export type Match = "any" | "all";

/** How a condition compares its field; the names are the server's. */
export type Operator = "is" | "isNot" | "contains" | "startsWith" | "endsWith";

/** One condition. The key identifies it on the page only. */
export interface Condition {
  readonly key: number;
  readonly field: string;
  readonly operator: Operator;
  readonly values: readonly string[];
}

/** Conditions that count together. The key identifies the group on the page only. */
export interface Group {
  readonly key: number;
  readonly match: Match;
  readonly conditions: readonly Condition[];
}

/** The rule while it is edited. */
export interface Rule {
  readonly match: Match;
  readonly groups: readonly Group[];
}

/** A rule as the server stores it: the same without keys. */
interface StoredRule {
  readonly match: Match;
  readonly groups: readonly { readonly match: Match; readonly conditions: readonly Omit<Condition, "key">[] }[];
}

let lastKey = 0;

/** Tells whether an operator compares a part of a name, so it takes one text instead of a choice of values. */
export const comparesText = (operator: Operator) => operator !== "is" && operator !== "isNot";

/** A new condition without values. */
export const newCondition = (field: string): Condition => ({ key: ++lastKey, field, operator: "is", values: [] });

/** A new group with one condition. */
export const newGroup = (field: string): Group => ({ key: ++lastKey, match: "any", conditions: [newCondition(field)] });

/**
 * Reads the stored rule.
 * @param json The rule, which the server has checked; null for none.
 */
export const readRule = (json: string | null): Rule => {
  const stored: StoredRule = json ? JSON.parse(json) : { match: "any", groups: [] };
  return {
    match: stored.match,
    groups: stored.groups.map((group) => ({ key: ++lastKey, match: group.match, conditions: group.conditions.map((condition) => ({ ...condition, key: ++lastKey })) })),
  };
};

/**
 * Writes the rule for the server, with texts trimmed.
 * @returns The JSON; null for a rule without groups.
 */
export const writeRule = (rule: Rule): string | null => {
  const stored: StoredRule = {
    match: rule.match,
    groups: rule.groups.map((group) => ({
      match: group.match,
      conditions: group.conditions.map(({ field, operator, values }) => ({ field, operator, values: values.map((value) => value.trim()) })),
    })),
  };
  return rule.groups.length === 0 ? null : JSON.stringify(stored);
};

/** Tells whether every condition has a value; only then the server accepts the rule. */
export const isComplete = (rule: Rule) =>
  rule.groups.every((group) => group.conditions.every((condition) => condition.values.length > 0 && condition.values.every((value) => value.trim() !== "")));

/** The rule with one group changed. */
export const changeGroup = (rule: Rule, key: number, change: (group: Group) => Group): Rule =>
  ({ ...rule, groups: rule.groups.map((group) => (group.key === key ? change(group) : group)) });

/** The rule with one condition replaced by another with the same key. */
export const changeCondition = (rule: Rule, next: Condition): Rule =>
  ({ ...rule, groups: rule.groups.map((group) => ({ ...group, conditions: group.conditions.map((condition) => (condition.key === next.key ? next : condition)) })) });

/** The rule without a condition or a group. A group that loses its last condition goes too. */
export const remove = (rule: Rule, key: number): Rule => ({
  ...rule,
  groups: rule.groups
    .filter((group) => group.key !== key)
    .map((group) => ({ ...group, conditions: group.conditions.filter((condition) => condition.key !== key) }))
    .filter((group) => group.conditions.length > 0),
});
