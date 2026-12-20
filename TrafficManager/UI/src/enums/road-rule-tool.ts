export enum RoadRuleToolState {
  Disabled = 0,
  EditLaneGroup = 1,
  EditLane = 2,
}

export enum MasterLaneRuleOption {
  None = 0,

  Prefer = 4,

  Forbidden = 1,

  Disallow = 2,
}

export enum SlaveLaneRuleOption {
  None = 0,

  Prefer = 1,

  Forbidden = 2,

  Disallow = 3,
}
