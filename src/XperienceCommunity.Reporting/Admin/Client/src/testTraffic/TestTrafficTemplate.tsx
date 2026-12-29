import { useEffect, useRef, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, ButtonSize, ConditionBuilder, ConditionGroup, ConditionOperatorLine, NotificationBarAlert } from "@kentico/xperience-admin-components";
import { STYLES } from "../dashboard/styles.ts";
import { culture, text } from "../dashboard/texts.ts";
import type { ChangeResult, FilterOption } from "../dashboard/types.ts";
import { ConditionCard, type TrafficField } from "./ConditionCard.tsx";
import { MatchSentence } from "./MatchSentence.tsx";
import { changeCondition, changeGroup, isComplete, newCondition, newGroup, readRule, remove, writeRule, type Match, type Rule } from "./rule.ts";

/** What the server passes to the TestTraffic template. */
interface TestTrafficProperties {
  readonly editor: {
    readonly fields: readonly TrafficField[];
    readonly rule: string | null;
    readonly isReadable: boolean;
  };
}

/** The CountEffect command's answer. */
interface Effect {
  readonly leftOut: number;
  readonly total: number;
  readonly problem: string | null;
}

/** How long the rule must rest before its effect is counted, in milliseconds. */
const REST = 600;

/** The word between two parts of a rule or a group. */
const between = (match: Match) => (match === "all" ? text("testtraffic.and") : text("testtraffic.or"));

/** The Test traffic page: which activities no number counts, built from groups of conditions, with its effect before it is saved. */
export const TestTrafficTemplate = ({ editor }: TestTrafficProperties) => {
  const { executeCommand } = usePageCommandProvider();
  const [rule, setRule] = useState(() => readRule(editor.rule));
  const [saved, setSaved] = useState(() => writeRule(rule));
  const [choices, setChoices] = useState<Readonly<Record<string, readonly FilterOption[] | null>>>({});
  const [effect, setEffect] = useState<Effect | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [unreadable, setUnreadable] = useState(!editor.isReadable);
  const [announcement, setAnnouncement] = useState("");
  const asked = useRef(new Set<string>());
  const page = useRef<HTMLDivElement>(null);
  const json = writeRule(rule);
  const complete = isComplete(rule);

  // Each field's values are read once, when a condition first uses it.
  useEffect(() => {
    for (const { field } of rule.groups.flatMap((group) => group.conditions)) {
      if (!asked.current.has(field) && editor.fields.some((item) => item.identifier === field)) {
        asked.current.add(field);
        void executeCommand<{ options: FilterOption[] | null }, { field: string }>("ListChoices", { field })
          .catch(() => undefined)
          .then((answer) => setChoices((current) => ({ ...current, [field]: answer?.options ?? null })));
      }
    }
  }, [rule]);

  useEffect(() => {
    setEffect(null);
    if (!complete || !json) {
      return;
    }
    let isCurrent = true;
    const timer = setTimeout(() => {
      void executeCommand<Effect, { rule: string }>("CountEffect", { rule: json })
        .catch(() => undefined)
        // An answer for an earlier rule would show the wrong number.
        .then((answer) => isCurrent && setEffect(answer ?? { leftOut: 0, total: 0, problem: text("testtraffic.nocount") }));
    }, REST);
    return () => {
      isCurrent = false;
      clearTimeout(timer);
    };
  }, [json, complete]);

  /**
   * Changes the rule.
   * @param next The rule.
   * @param focus A selector of what gets the focus once the change is drawn, when the change took the focused button away or added something.
   */
  const change = (next: Rule, focus?: string) => {
    setRule(next);
    setProblem(null);
    setAnnouncement("");
    if (focus) {
      setTimeout(() => page.current?.querySelector<HTMLElement>(focus)?.focus());
    }
  };

  const save = async () => {
    setSaving(true);
    const answer = await executeCommand<ChangeResult, { rule: string | null }>("SaveRule", { rule: json }).catch(() => undefined);
    setSaving(false);
    setProblem(answer?.saved ? null : (answer?.message ?? text("testtraffic.savefailed")));
    if (answer?.saved) {
      setSaved(json);
      setUnreadable(false);
    }
  };

  const number = (value: number) => value.toLocaleString(culture());
  const first = editor.fields[0]!.identifier;
  const status = rule.groups.length === 0 ? text("testtraffic.none")
    : !complete ? text("testtraffic.unfinished")
      : !effect ? text("testtraffic.counting")
        : effect.problem ?? text("testtraffic.effect", { leftOut: number(effect.leftOut), total: number(effect.total) });

  return (
    <div className="rp-page" ref={page}>
      <style>{STYLES}</style>
      <div className="rp-head">
        <h1>{text("testtraffic.headline")}</h1>
        <Button label={text("testtraffic.save")} color={ButtonColor.Primary} disabled={(json === saved && !unreadable) || !complete} inProgress={saving} onClick={() => void save()} />
      </div>
      <p className="rp-tt-intro">{text("testtraffic.intro")}</p>
      {unreadable && <NotificationBarAlert>{text("testtraffic.unreadable")}</NotificationBarAlert>}
      {problem && <NotificationBarAlert>{problem}</NotificationBarAlert>}
      <p className="rp-tt-effect" role="status">{status}</p>
      <span className="rp-sr" role="status">{announcement}</span>
      <div className="rp-tt">
        <ConditionBuilder actionLabel={text("testtraffic.addgroup")} isActionVisible={false}>
          {rule.groups.length > 0 && (
            <MatchSentence before={text("testtraffic.groups.before")} after={text("testtraffic.groups.after")} match={rule.match} onChange={(match) => change({ ...rule, match })} />
          )}
          {rule.groups.flatMap((group, index) => [
            ...(index > 0 ? [<ConditionOperatorLine key={`line-${group.key}`} operator={between(rule.match)} />] : []),
            <div key={group.key} role="group" aria-label={text("testtraffic.group", { number: index + 1 })}>
              <ConditionGroup actionLabel={text("testtraffic.addcondition")} isActionVisible={false}>
                <div className="rp-tt-ghead">
                  <h2>{text("testtraffic.group", { number: index + 1 })}</h2>
                  <Button label={text("testtraffic.removegroup")} aria-label={text("testtraffic.removegroup.label", { number: index + 1 })} icon="xp-bin" color={ButtonColor.Quinary} size={ButtonSize.S}
                    onClick={() => {
                      change(remove(rule, group.key), "[data-add-group] button");
                      setAnnouncement(text("testtraffic.group.removed"));
                    }} />
                </div>
                <MatchSentence before={text("testtraffic.conditions.before")} after={text("testtraffic.conditions.after")} match={group.match}
                  onChange={(match) => change(changeGroup(rule, group.key, (current) => ({ ...current, match })))} />
                {group.conditions.flatMap((condition, place) => [
                  ...(place > 0 ? [<ConditionOperatorLine key={`line-${condition.key}`} operator={between(group.match)} />] : []),
                  <ConditionCard key={condition.key} condition={condition} fields={editor.fields} options={choices[condition.field]} number={place + 1}
                    onChange={(next) => change(changeCondition(rule, next))}
                    onRemove={() => {
                      change(remove(rule, condition.key), group.conditions.length > 1 ? `[data-add="${group.key}"] button` : "[data-add-group] button");
                      setAnnouncement(text("testtraffic.condition.removed"));
                    }} />,
                ])}
                <div data-add={group.key}>
                  <Button label={text("testtraffic.addcondition")} icon="xp-plus" color={ButtonColor.Tertiary} size={ButtonSize.S}
                    onClick={() => {
                      const added = newCondition(first);
                      change(changeGroup(rule, group.key, (current) => ({ ...current, conditions: [...current.conditions, added] })), `[data-key="${added.key}"] input`);
                    }} />
                </div>
              </ConditionGroup>
            </div>,
          ])}
          <div data-add-group>
            <Button label={text("testtraffic.addgroup")} icon="xp-plus" color={ButtonColor.Secondary}
              onClick={() => {
                const added = newGroup(first);
                change({ ...rule, groups: [...rule.groups, added] }, `[data-key="${added.conditions[0]!.key}"] input`);
              }} />
          </div>
        </ConditionBuilder>
      </div>
    </div>
  );
};
