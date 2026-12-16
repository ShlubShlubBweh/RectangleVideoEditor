-- local rectangleTools = skare.require("packB.subFolder.RectangleTools")

local skareTypes = {
  sprite = "sprite",
  rectangle = "rectangle",
}

local function createRectangle(x, y, width, height, colorIndex)
  
  return {
    skareType = skareTypes.rectangle
    x = x,
    y = y,
    width = width,
    height = height,
    colorIndex = colorIndex
  }
end

function skare.draw(elapsedSeconds, parameters, assets)
  
  return {
    createRectangle(0, 0, 50, 50, 0),
    createRectangle(70, 0, 50, 50, 1),
    {skareType = skareTypes.sprite, }
  }
end

return {
  assets = {
    
    -- A reference to this asset will be passed to skare.draw, in the "assets" argument, under the field ".firstSprite".
    ["firstSprite"] = {
      assetType = "sprite", -- Maybe eventually skare.types.sprite.
      required = true, -- If true and no such asset is bound to this effect instance, then skare.draw won't be called.
    },
    
    ["firstAnim"] = {
      assetType = "animation", -- Maybe eventually skare.assetTypes.animation.
      required = false,
    }
  },
}