using Vintagestory.API.Client;

namespace Sylvaren;

public static class FlatShader
{
    public static IStandardShaderProgram UseFlatShader(this IRenderAPI render, double x, double y, double z)
    {
        var shader = render.PreparedStandardShader((int)x, (int)y, (int)z);
        shader.ViewMatrix = render.CameraMatrixOriginf;
        shader.ProjectionMatrix = render.CurrentProjectionMatrix;
        shader.NormalShaded = 0;
        shader.ExtraGodray = 0;
        shader.SsaoAttn = 0;
        shader.OverlayOpacity = 0;
        return shader;
    }
}
