import RoadRuleToolSvg from 'assets/images/tool-button/road-rule-tool.svg'

export default function RoadRuleToolIcon(props: React.SVGProps<SVGSVGElement>) {
  return (
    <RoadRuleToolSvg
      {...props}
      style={{
        height: '2.3em',
        width: '2.3em',
        fontSize: 'inherit',
        ...props.style,
      }}
    />
  )
}
