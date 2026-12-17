local function createRectangle(x, y, width, height, colorIndex)
  
  return {
    skareType = "rectangle", -- Notice the "skareType", an example of way to tell C# whether to draw a rectangle or a sprite
    x = x,
    y = y,
    width = width,
    height = height,
    colorIndex = colorIndex
  }
end

function skare.draw(elapsedSeconds, parameters, assets)
  local heroImage = assets.heroImage
  local heroWalk = assets.heroWalk
  
  return {
    -- Draws some rectangles
    createRectangle(0, 0, 50, 50, 0),
    createRectangle(70, 0, 50, 50, 1),
    
    -- Tells C# to draw the image that it assigned to assets.heroImage
    {
      skareType = "sprite",
      source = heroImage,
      sourceX = 0,
      -- Other arguments
    },
    
    -- Tells C# to draw the animation that it assigned to assets.heroWalk
    {
      skareType = "sprite",
      source = heroWalk,
      -- Other arguments
    }
  }
end

return {
  
  -- A table that lets C# know what kind of assets 
  assetSlots = {
    
    -- A reference to this asset will be passed to skare.draw, in the "assets" argument, under the field ".heroImage".
    ["heroImage"] = {
      displayName = "Hero image", -- The name to display in the editor, hinting at what kind of asset is expected.
      assetType = "image", -- The type of asset needed.
      required = true, -- When C# attempts to execute this effect script, if a slot with "required == true" is not filled, then C# will skip the effect instead of executing it.
    },
    
    ["heroWalk"] = {
      displayName = "Hero walk",
      assetType = "animation",
      required = true,
    }
  },
}