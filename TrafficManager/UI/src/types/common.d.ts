export interface Camera {
  worldToCameraMatrix: number[16]
  projectionMatrix: number[16]
  nearClipPlane: number
  screenWidth: number
  screenHeight: number
  pixelRect: PixelRect
}

export interface PixelRect {
  x: number
  y: number
  width: number
  height: number
}
