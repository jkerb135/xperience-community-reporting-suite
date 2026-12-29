import { Button, ButtonColor, ButtonSize, Input, MenuItem, NotificationBarWarning, Select } from "@kentico/xperience-admin-components";
import { MultiSelect } from "../dashboard/MultiSelect.tsx";
import { text } from "../dashboard/texts.ts";
import type { FilterOption } from "../dashboard/types.ts";
import { comparesText, type Condition, type Operator } from "./rule.ts";

/** A field conditions can use. */
export interface TrafficField {
  readonly identifier: string;
  readonly name: string;
  /** Whether conditions can compare a part of its values' names. */
  readonly hasText: boolean;
}

interface ConditionCardProps {
  readonly condition: Condition;
  readonly fields: readonly TrafficField[];
  /** The field's values in the data; null when they couldn't be read, undefined while they load. */
  readonly options: readonly FilterOption[] | null | undefined;
  /** The place in the group, from 1, which tells the conditions apart for screen readers. */
  readonly number: number;
  readonly onChange: (condition: Condition) => void;
  readonly onRemove: () => void;
}

/** The operators with their texts, while drawing. */
const operators = (): readonly (readonly [Operator, string])[] => [
  ["is", text("testtraffic.is")],
  ["isNot", text("testtraffic.isnot")],
  ["contains", text("testtraffic.contains")],
  ["startsWith", text("testtraffic.startswith")],
  ["endsWith", text("testtraffic.endswith")],
];

/** One condition: a field, how it is compared, and values from the data or typed. The Remove button has a name, which that of Kentico's own card lacks. */
export const ConditionCard = ({ condition, fields, options, number, onChange, onRemove }: ConditionCardProps) => {
  const field = fields.find((item) => item.identifier === condition.field);
  const name = field?.name ?? condition.field;
  return (
    <div className="rp-tt-card" role="group" aria-label={text("testtraffic.condition", { number, field: name })} data-key={condition.key}>
      {field ? (
        <div className="rp-tt-inputs">
          <div className="rp-tt-field">
            <Select label={text("testtraffic.field")} value={condition.field}
              // Values of one field mean nothing for another.
              onChange={(value) => value && value !== condition.field && onChange({ ...condition, field: value, operator: "is", values: [] })}>
              {fields.map((item) => <MenuItem key={item.identifier} primaryLabel={item.name} value={item.identifier} />)}
            </Select>
          </div>
          <div className="rp-tt-operator">
            <Select label={text("testtraffic.operator")} value={condition.operator}
              onChange={(value) => {
                const operator = value as Operator | undefined;
                if (operator) {
                  // A page's value is an ID, which is no text to look for, so values stay only between operators of one kind.
                  onChange({ ...condition, operator, values: comparesText(operator) === comparesText(condition.operator) ? condition.values : [] });
                }
              }}>
              {operators().filter(([operator]) => field.hasText || !comparesText(operator)).map(([operator, label]) => <MenuItem key={operator} primaryLabel={label} value={operator} />)}
            </Select>
          </div>
          <div className="rp-tt-values">
            {comparesText(condition.operator) ? (
              <Input label={text("testtraffic.text")} value={condition.values[0] ?? ""} onChange={(event) => onChange({ ...condition, values: event.target.value === "" ? [] : [event.target.value] })} />
            ) : (
              <MultiSelect
                label={text("testtraffic.values")}
                // A typed or stored value needs an option of its own, or nobody could take it out.
                options={[...(options ?? []), ...condition.values.filter((value) => !options?.some((option) => option.value === value)).map((value) => ({ value, label: value }))]}
                chosen={condition.values}
                onChange={(values) => onChange({ ...condition, values })}
                none={options === undefined ? text("testtraffic.loading") : text("testtraffic.choose")}
                addLabel={(typed) => text("testtraffic.add", { value: typed })}
              />
            )}
            {options === null && !comparesText(condition.operator) && <p className="rp-hint">{text("testtraffic.novalues")}</p>}
          </div>
        </div>
      ) : (
        <NotificationBarWarning>{text("testtraffic.gone", { field: condition.field })}</NotificationBarWarning>
      )}
      <Button label={text("testtraffic.remove")} aria-label={text("testtraffic.remove.label", { number, field: name })} icon="xp-bin" color={ButtonColor.Quinary} size={ButtonSize.S} onClick={onRemove} />
    </div>
  );
};
