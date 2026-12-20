import BaseTipArea from 'components/base/base-tip-area'
import { Dropdown, DropdownItem, DropdownToggle, PanelFoldout } from 'cs2/ui'
import { FieldState } from 'enums'
import {
  MasterLaneRuleOption,
  SlaveLaneRuleOption,
} from 'enums/road-rule-tool'
import { useTranslate } from 'hooks/translate'
import { Fragment } from 'react'
import { VehicleValues, FieldValue } from 'types'
import type {
  RoadRuleMasterLaneRule,
  RoadRuleSlaveLaneRule,
} from 'types/road-rule-tool'

const vehicles = [
  'personalCar',
  'taxi',
  'publicTransport',
  'deliveryTruck',
  'maintenance',
  'ambulance',
  'hearse',
  'garbageTruck',
  'fireTruck',
  'police',
  'postVan',
  'bicycle',
] as const

type Vehicle = (typeof vehicles)[number]

const groups = [
  { name: 'Emergency', vehicles: ['ambulance', 'fireTruck', 'police'] },
  {
    name: 'Service',
    vehicles: ['garbageTruck', 'hearse', 'maintenance', 'postVan'],
  },
  { name: 'Public', vehicles: ['publicTransport', 'taxi'] },
  { name: 'Private', vehicles: ['deliveryTruck', 'personalCar'] },
] as const

export function vehicleRuleChange<T>(
  rules: VehicleValues<T>,
  selected: readonly Vehicle[],
  value: T,
): VehicleValues<T> {
  return Object.fromEntries(
    vehicles.map((key) => [
      key,
      selected.includes(key)
        ? { state: FieldState.Applied, value }
        : { state: FieldState.PartiallyApplied, value: rules[key].value },
    ]),
  ) as VehicleValues<T>
}

export function mergeMasterLaneVehicleRules(
  first: VehicleValues<RoadRuleMasterLaneRule>,
  next: VehicleValues<RoadRuleMasterLaneRule>,
): VehicleValues<RoadRuleMasterLaneRule> {
  return Object.fromEntries(
    vehicles.map((key) => {
      const left = first[key]
      const right = next[key]
      const sameOption = left.value.option === right.value.option
      const field: FieldValue<RoadRuleMasterLaneRule> = {
        state:
          left.state === FieldState.Applied &&
          right.state === FieldState.Applied &&
          sameOption
            ? FieldState.Applied
            : FieldState.PartiallyApplied,
        value: sameOption
          ? left.value
          : { ...left.value, option: MasterLaneRuleOption.None },
      }
      return [key, field]
    }),
  ) as VehicleValues<RoadRuleMasterLaneRule>
}

export function mergeSlaveLaneVehicleRules(
  first: VehicleValues<RoadRuleSlaveLaneRule>,
  next: VehicleValues<RoadRuleSlaveLaneRule>,
): VehicleValues<RoadRuleSlaveLaneRule> {
  return Object.fromEntries(
    vehicles.map((key) => {
      const left = first[key]
      const right = next[key]
      const sameOption = left.value.option === right.value.option
      const field: FieldValue<RoadRuleSlaveLaneRule> = {
        state:
          left.state === FieldState.Applied &&
          right.state === FieldState.Applied &&
          sameOption
            ? FieldState.Applied
            : FieldState.PartiallyApplied,
        value: sameOption
          ? left.value
          : { ...left.value, option: SlaveLaneRuleOption.None },
      }
      return [key, field]
    }),
  ) as VehicleValues<RoadRuleSlaveLaneRule>
}

type VehicleRulesRowsProps =
  | {
      laneType: 'master'
      rules: VehicleValues<RoadRuleMasterLaneRule>
      toLabel: (option: MasterLaneRuleOption) => string
      onOptionChange: (
        selected: readonly Vehicle[],
        option: MasterLaneRuleOption,
      ) => void
    }
  | {
      laneType: 'slave'
      rules: VehicleValues<RoadRuleSlaveLaneRule>
      toLabel: (option: SlaveLaneRuleOption) => string
      onOptionChange: (
        selected: readonly Vehicle[],
        option: SlaveLaneRuleOption,
      ) => void
    }

function renderOptions<T extends number>(
  values: { None: T; Prefer: T; Forbidden: T; Disallow: T },
  toLabel: (option: T) => string,
  onChange: (option: T) => void,
) {
  function item(option: T) {
    return (
      <DropdownItem onChange={() => onChange(option)} value={option}>
        {toLabel(option)}
      </DropdownItem>
    )
  }

  return (
    <>
      {item(values.None)}
      {item(values.Prefer)}
      {item(values.Forbidden)}
      {item(values.Disallow)}
    </>
  )
}

export default function VehicleRulesRows(props: VehicleRulesRowsProps) {
  const { t } = useTranslate()

  function renderRule(
    name: string,
    selected: readonly [Vehicle, ...Vehicle[]],
  ) {
    const firstRule = props.rules[selected[0]]
    const label =
      props.laneType === 'master'
        ? props.toLabel(props.rules[selected[0]].value.option)
        : props.toLabel(props.rules[selected[0]].value.option)
    const mixed = selected.some((vehicle) => {
      const rule = props.rules[vehicle]
      return (
        rule.state === FieldState.PartiallyApplied ||
        rule.value.option !== firstRule.value.option
      )
    })

    return (
      <div className='row-with-hover-effect'>
        <span style={{ flex: 1 }}>{`${t(name)}${mixed ? '*' : ''}`}</span>
        <Dropdown
          content={
            props.laneType === 'master'
              ? renderOptions(MasterLaneRuleOption, props.toLabel, (option) =>
                  props.onOptionChange(selected, option),
                )
              : renderOptions(SlaveLaneRuleOption, props.toLabel, (option) =>
                  props.onOptionChange(selected, option),
                )
          }
        >
          <BaseTipArea
            position='right'
            tooltip={t('EdgeRulesEditor.RulesEditorPage.RuleTooltip')}
          >
            <DropdownToggle style={{ width: '8em', margin: '0 0.5em' }}>
              {label}
            </DropdownToggle>
          </BaseTipArea>
        </Dropdown>
      </div>
    )
  }

  return (
    <PanelFoldout
      header={t('EdgeRulesEditor.RulesEditorPage.VehicleTypes')}
      initialExpanded
    >
      {groups.map((group) => (
        <div key={group.name}>
          {renderRule(
            `EdgeRulesEditor.VehicleGroup.${group.name}`,
            group.vehicles,
          )}
          <div style={{ fontSize: '0.9em' }}>
            <PanelFoldout
              header={t('EdgeRulesEditor.RulesEditorPage.VehicleDetails')}
            >
              <div className='horizontal-gap' />
              {group.vehicles.map((vehicle, index) => (
                <Fragment key={vehicle}>
                  {index > 0 && <div className='horizontal-divider-with-gap' />}
                  {renderRule(`EdgeRulesEditor.Vehicle.${vehicle}`, [vehicle])}
                </Fragment>
              ))}
            </PanelFoldout>
          </div>
          <div className='horizontal-divider-with-gap' />
        </div>
      ))}
      {renderRule('EdgeRulesEditor.Vehicle.bicycle', ['bicycle'])}
    </PanelFoldout>
  )
}
