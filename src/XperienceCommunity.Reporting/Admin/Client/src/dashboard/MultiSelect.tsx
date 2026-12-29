import { useId, useMemo, useRef } from "react";
import { Icon, Tag } from "@kentico/xperience-admin-components";
import Select, { components, type ClearIndicatorProps, type DropdownIndicatorProps, type MenuListProps, type MultiValueProps, type OptionProps, type SelectInstance } from "react-select";
import CreatableSelect from "react-select/creatable";
import { chosenAfter } from "./choices.ts";
import { text } from "./texts.ts";
import type { FilterOption } from "./types.ts";

interface MultiSelectProps {
  readonly label: string;
  readonly options: readonly FilterOption[];
  /** The values of the chosen options. */
  readonly chosen: readonly string[];
  /** Gets the values chosen after a change, in the order of the options; a chosen value without an option stays. */
  readonly onChange: (chosen: string[]) => void;
  /** What shows, and is read out, while nothing is chosen. */
  readonly none: string;
  /** Lets people type a value that isn't in the list, and words the choice that adds it. Without it, only the options can be chosen. */
  readonly addLabel?: (typed: string) => string;
}

/** A chosen option as Kentico's tag, with a button that takes it out. */
const ChosenTag = ({ data, removeProps }: MultiValueProps<FilterOption, true>) => (
  // The select opens its list on mouse down, unless the event is already handled.
  <div className="rp-ms-tag" onMouseDown={(event) => event.preventDefault()}>
    <Tag label={data.label} onRemoveClick={() => removeProps.onClick?.(undefined as never)} />
  </div>
);

/** An option of the list, with a check mark when it is chosen. */
const CheckedOption = (props: OptionProps<FilterOption, true>) => (
  <components.Option {...props}>
    <span className="rp-ms-check" aria-hidden="true">{props.isSelected && <Icon name="xp-cb-check-sign" />}</span>
    <span>{props.label}</span>
  </components.Option>
);

/** The list of options. Browsers make a list that scrolls a Tab stop of its own; as it closes when the field loses the focus, Tab would lead nowhere. */
const List = (props: MenuListProps<FilterOption, true>) => <components.MenuList {...props} innerProps={{ ...props.innerProps, tabIndex: -1 }} />;

/** The arrow at the end of the field. */
const Arrow = (props: DropdownIndicatorProps<FilterOption, true>) => (
  <components.DropdownIndicator {...props}><Icon name={props.selectProps.menuIsOpen ? "xp-chevron-up" : "xp-chevron-down"} /></components.DropdownIndicator>
);

/** The button that takes out every choice; the mouse's shortcut, as the keyboard has Backspace. */
const Clear = (props: ClearIndicatorProps<FilterOption, true>) => (
  <components.ClearIndicator {...props}><Icon name="xp-times-circle" /></components.ClearIndicator>
);

/** The replaced parts; module-level, because a new object on each render would remount them and lose the focus. */
const PARTS = { MultiValue: ChosenTag, Option: CheckedOption, MenuList: List, DropdownIndicator: Arrow, ClearIndicator: Clear };

/** A field to choose several options from a list that filters as people type. It looks like the multi-select of Kentico's forms, which is built on the same package but not exported. */
export const MultiSelect = ({ label, options: given, chosen, onChange, none, addLabel }: MultiSelectProps) => {
  const id = useId();
  // Callers build the options anew on each render. The select tells them apart by reference, so new ones would move the keyboard's place back to the top.
  const options = useMemo(() => given, [JSON.stringify(given)]);
  const select = useRef<SelectInstance<FilterOption, true>>(null);
  const Field = addLabel ? CreatableSelect : Select;
  return (
    <div className="rp-ms">
      <label htmlFor={id}>{label}</label>
      <Field<FilterOption, true>
        ref={select}
        inputId={id}
        isMulti
        unstyled
        options={options}
        value={options.filter((option) => chosen.includes(option.value))}
        onChange={(next) => onChange(chosenAfter(options, chosen, next.map((option) => option.value)))}
        placeholder={none}
        {...(addLabel && {
          formatCreateLabel: addLabel,
          onCreateOption: (typed: string) => onChange([...chosen, typed.trim()]),
        })}
        noOptionsMessage={({ inputValue }) => (inputValue ? text("select.nomatch") : text("select.empty"))}
        // Escape closes an open list only; without this, the side panel around it would close too and drop the choices.
        onKeyDown={(event) => event.key === "Escape" && select.current?.props.menuIsOpen && event.stopPropagation()}
        tabSelectsValue={false}
        closeMenuOnSelect={false}
        hideSelectedOptions={false}
        components={PARTS}
        classNames={{
          control: ({ isFocused }) => (isFocused ? "rp-ms-control rp-ms-focused" : "rp-ms-control"),
          valueContainer: () => "rp-ms-values",
          placeholder: () => "rp-ms-none",
          indicatorsContainer: () => "rp-ms-buttons",
          menu: () => "rp-ms-menu",
          option: ({ isFocused, isSelected }) => `rp-ms-option${isSelected ? " rp-ms-chosen" : ""}${isFocused ? " rp-ms-active" : ""}`,
          noOptionsMessage: () => "rp-ms-empty",
        }}
      />
    </div>
  );
};
