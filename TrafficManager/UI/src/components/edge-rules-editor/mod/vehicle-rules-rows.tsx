import BaseTipArea from 'components/base/base-tip-area'
import Range from 'components/common/range'
import { Dropdown, DropdownItem, DropdownToggle, PanelFoldout } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import { Fragment } from 'react'
import { VehicleValues, FieldValue } from 'types'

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
        ? { state: 0, value }
        : { state: 1, value: rules[key].value },
    ]),
  ) as VehicleValues<T>
}

export function mergeVehicleRules<
  T extends { option: number; fixedCost?: number },
>(first: VehicleValues<T>, next: VehicleValues<T>): VehicleValues<T> {
  return Object.fromEntries(
    vehicles.map((key) => {
      const left = first[key]
      const right = next[key]
      const sameOption = left.value.option === right.value.option
      const field: FieldValue<T> = {
        state:
          left.state === 0 &&
          right.state === 0 &&
          sameOption &&
          left.value.fixedCost === right.value.fixedCost
            ? 0
            : 1,
        value: sameOption ? left.value : { ...left.value, option: 0 },
      }
      return [key, field]
    }),
  ) as VehicleValues<T>
}

export default function VehicleRulesRows<
  T extends { option: number; fixedCost?: number },
>(props: {
  rules: VehicleValues<T>
  options: string[]
  onOptionChange: (selected: readonly Vehicle[], option: number) => void
  onFixedCostChange?: (selected: readonly Vehicle[], value: number) => void
}) {
  const { t } = useTranslate()

  function renderRule(
    name: string,
    selected: readonly [Vehicle, ...Vehicle[]],
  ) {
    const firstRule = props.rules[selected[0]]
    const option = props.options[firstRule.value.option]
    const mixed = selected.some((vehicle) => {
      const rule = props.rules[vehicle]
      return (
        rule.state === 1 ||
        rule.value.option !== firstRule.value.option ||
        rule.value.fixedCost !== firstRule.value.fixedCost
      )
    })

    return (
      <div>
        <div className='row-with-hover-effect'>
          <span style={{ flex: 1 }}>{`${t(name)}${mixed ? '*' : ''}`}</span>
          <Dropdown
            content={props.options.map((option, index) => (
              <DropdownItem
                key={option}
                onChange={(value) => props.onOptionChange(selected, value)}
                value={index}
              >
                {t(option)}
              </DropdownItem>
            ))}
          >
            <BaseTipArea
              position='right'
              tooltip={t('EdgeRulesEditor.RulesEditorPage.RuleTooltip')}
            >
              <DropdownToggle style={{ width: '8em', margin: '0 0.5em' }}>
                {option && t(option)}
              </DropdownToggle>
            </BaseTipArea>
          </Dropdown>
        </div>
        <Range
          textFieldRegExp='^[0-9]*$'
          className='row-with-hover-effect'
          defaultValue={0}
          disabled={
            !props.onFixedCostChange ||
            selected.some((vehicle) => props.rules[vehicle].value.option !== 3)
          }
          enableTextField
          formatValue={(value) => `${mixed ? '*' : ''}${value}`}
          label={t('EdgeRulesEditor.RulesEditorPage.FixedCost')}
          onValueChange={(value) => props.onFixedCostChange?.(selected, value)}
          range={{ max: 65535, min: 0, step: 1, type: 'step' }}
          singleLine
          value={firstRule.value.fixedCost ?? 0}
        />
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
