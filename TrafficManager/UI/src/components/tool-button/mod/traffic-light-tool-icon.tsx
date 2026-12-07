import TrafficLightToolSvg from 'assets/images/tool-button/traffic-light-tool.svg'

export default function TrafficLightToolIcon(
  props: React.SVGProps<SVGSVGElement>,
) {
  return (
    <TrafficLightToolSvg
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
