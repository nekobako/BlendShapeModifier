# `Transfer` Expression
An expression that transfers a blend shape from another renderer.  
For example, you can make clothes follow a blend shape of the body even if the clothes have no matching blend shape.

| Item | Description |
| --- | --- |
| Renderer | Sets the renderer that has the blend shape to transfer. |
| Name | Sets the name of the blend shape to transfer. |
| Weight | Sets the weight of the blend shape to transfer. |
| Max Distance | Sets the maximum distance from the surface of the renderer, in meters. The influence attenuates beyond half of this distance. |

> [!IMPORTANT]
> The transfer is based on the current appearance of both renderers.  
> Set the blend shapes of the renderers so that the clothes fit the body before using this expression.

> [!TIP]
> If the clothes fit the body with the blend shape already applied, set the weight to `-100` to create a blend shape that undoes the deformation.
