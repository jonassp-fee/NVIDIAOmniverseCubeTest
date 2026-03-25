using System.Text;

namespace OmniverseConnector;

/// <summary>
/// Generator for USDA (ASCII USD) content
/// Creates simple USD scenes without requiring the full OpenUSD C++ SDK
/// </summary>
public static class UsdGenerator
{
    /// <summary>
    /// Generate a simple USDA scene with a cube
    /// </summary>
    /// <param name="cubeName">Name of the cube prim</param>
    /// <param name="size">Size of the cube</param>
    /// <param name="position">Position of the cube (x, y, z)</param>
    /// <param name="color">RGB color of the cube (0-1 range)</param>
    /// <returns>USDA content as a string</returns>
    public static string GenerateCubeScene(
        string cubeName = "MyCube",
        double size = 100.0,
        (double x, double y, double z)? position = null,
        (float r, float g, float b)? color = null)
    {
        var pos = position ?? (0, 100, 0);
        var col = color ?? (0.2f, 0.5f, 0.8f);

        var sb = new StringBuilder();
        
        // USD header with proper stage metadata
        sb.AppendLine("#usda 1.0");
        sb.AppendLine("(");
        sb.AppendLine("    defaultPrim = \"World\"");
        sb.AppendLine("    doc = \"F.EE Simple Cube Scene\"");
        sb.AppendLine("    metersPerUnit = 0.01");
        sb.AppendLine("    upAxis = \"Y\"");
        sb.AppendLine("    startTimeCode = 0");
        sb.AppendLine("    endTimeCode = 100");
        sb.AppendLine("    timeCodesPerSecond = 24");
        sb.AppendLine("    framesPerSecond = 24");
        sb.AppendLine(")");
        sb.AppendLine();
        
        // Root Xform
        sb.AppendLine("def Xform \"World\"");
        sb.AppendLine("{");
        
        // Cube geometry
        sb.AppendLine($"    def Cube \"{cubeName}\"");
        sb.AppendLine("    {");
        sb.AppendLine($"        double size = {size}");
        sb.AppendLine($"        color3f[] primvars:displayColor = [({col.r}, {col.g}, {col.b})]");
        sb.AppendLine($"        float3 xformOp:translate = ({pos.x}, {pos.y}, {pos.z})");
        sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:translate\"]");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        
        return sb.ToString();
    }

    /// <summary>
    /// Generate a more complex USDA scene with cube, light, and physics
    /// </summary>
    /// <param name="cubeName">Name of the cube prim</param>
    /// <param name="cubeSize">Size of the cube</param>
    /// <param name="cubePosition">Position of the cube</param>
    /// <param name="cubeRotation">Rotation of the cube in degrees (x, y, z)</param>
    /// <returns>USDA content with cube at specified rotation</returns>
    public static string GenerateComplexCubeScene(
        string cubeName = "PhysicsCube",
        double cubeSize = 100.0,
        (double x, double y, double z)? cubePosition = null,
        (double x, double y, double z)? cubeRotation = null)
    {
        var pos = cubePosition ?? (0, 300, 0);
        var rot = cubeRotation ?? (0, 0, 0);

        var sb = new StringBuilder();
        
        // USD header with complete stage metadata for Omniverse compatibility
        sb.AppendLine("#usda 1.0");
        sb.AppendLine("(");
        sb.AppendLine("    defaultPrim = \"World\"");
        sb.AppendLine("    doc = \"F.EE Omniverse Test Scene\"");
        sb.AppendLine("    metersPerUnit = 0.01");
        sb.AppendLine("    upAxis = \"Y\"");
        sb.AppendLine("    kilogramsPerUnit = 1.0");
        sb.AppendLine("    startTimeCode = 0");
        sb.AppendLine("    endTimeCode = 100");
        sb.AppendLine("    timeCodesPerSecond = 24");
        sb.AppendLine("    framesPerSecond = 24");
        sb.AppendLine("    subLayers = [");
        sb.AppendLine("    ]");
        sb.AppendLine(")");
        sb.AppendLine();
        
        // Root Xform
        sb.AppendLine("def Xform \"World\" (");
        sb.AppendLine("    kind = \"assembly\"");
        sb.AppendLine(")");
        sb.AppendLine("{");
        
        // Physics Scene (disabled to allow animation)
        sb.AppendLine("    def PhysicsScene \"physicsScene\"");
        sb.AppendLine("    {");
        sb.AppendLine("        vector3f physics:gravityDirection = (0, -1, 0)");
        sb.AppendLine("        float physics:gravityMagnitude = 981");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Cube with dynamic rotation
        sb.AppendLine($"    def Cube \"{cubeName}\" (");
        sb.AppendLine("        kind = \"component\"");
        sb.AppendLine("    )");
        sb.AppendLine("    {");
        sb.AppendLine($"        double size = {cubeSize}");
        sb.AppendLine("        color3f[] primvars:displayColor = [(0.463, 0.725, 0.0)]");
        sb.AppendLine($"        float3 xformOp:translate = ({pos.x}, {pos.y}, {pos.z})");
        sb.AppendLine($"        float3 xformOp:rotateXYZ = ({rot.x}, {rot.y}, {rot.z})");
        sb.AppendLine("        float3 xformOp:scale = (1, 1, 1)");
        sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:translate\", \"xformOp:rotateXYZ\", \"xformOp:scale\"]");
        sb.AppendLine();
        sb.AppendLine("        # Physics properties (disabled to allow animation)");
        sb.AppendLine("        bool physics:rigidBodyEnabled = 0");
        sb.AppendLine("        bool physics:collisionEnabled = 0");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Ground plane
        sb.AppendLine("    def Mesh \"GroundPlane\" (");
        sb.AppendLine("        kind = \"component\"");
        sb.AppendLine("    )");
        sb.AppendLine("    {");
        sb.AppendLine("        int[] faceVertexCounts = [4]");
        sb.AppendLine("        int[] faceVertexIndices = [0, 1, 2, 3]");
        sb.AppendLine("        point3f[] points = [(-500, 0, -500), (-500, 0, 500), (500, 0, 500), (500, 0, -500)]");
        sb.AppendLine("        normal3f[] normals = [(0, 1, 0), (0, 1, 0), (0, 1, 0), (0, 1, 0)]");
        sb.AppendLine("        color3f[] primvars:displayColor = [(0.5, 0.5, 0.5)]");
        sb.AppendLine();
        sb.AppendLine("        # Static collision mesh");
        sb.AppendLine("        bool physics:collisionEnabled = 1");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Distant light
        sb.AppendLine("    def DistantLight \"DistantLight\" (");
        sb.AppendLine("        kind = \"component\"");
        sb.AppendLine("    )");
        sb.AppendLine("    {");
        sb.AppendLine("        float intensity = 500");
        sb.AppendLine("        color3f color = (1.0, 1.0, 0.745)");
        sb.AppendLine("        float angle = 0.53");
        sb.AppendLine("        float3 xformOp:rotateXYZ = (139, 44, 190)");
        sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:rotateXYZ\"]");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Dome light
        sb.AppendLine("    def DomeLight \"DomeLight\" (");
        sb.AppendLine("        kind = \"component\"");
        sb.AppendLine("    )");
        sb.AppendLine("    {");
        sb.AppendLine("        float intensity = 900");
        sb.AppendLine("        float3 xformOp:rotateXYZ = (270, 270, 0)");
        sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:rotateXYZ\"]");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Camera
        sb.AppendLine("    def Camera \"Camera\" (");
        sb.AppendLine("        kind = \"component\"");
        sb.AppendLine("    )");
        sb.AppendLine("    {");
        sb.AppendLine("        float2 clippingRange = (1, 10000000)");
        sb.AppendLine("        float focalLength = 25");
        sb.AppendLine("        float focusDistance = 400");
        sb.AppendLine("        float fStop = 0");
        sb.AppendLine("        float horizontalAperture = 20.955");
        sb.AppendLine("        float verticalAperture = 15.2908");
        sb.AppendLine("        token projection = \"perspective\"");
        sb.AppendLine("        float3 xformOp:translate = (0, 200, 500)");
        sb.AppendLine("        float3 xformOp:rotateXYZ = (-20, 0, 0)");
        sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:translate\", \"xformOp:rotateXYZ\"]");
        sb.AppendLine("    }");
        
        sb.AppendLine("}");
        
        return sb.ToString();
    }

    /// <summary>
    /// Generate a simple box mesh with materials
    /// </summary>
    public static string GenerateBoxWithMaterial(
        string boxName = "MaterialBox",
        double size = 50.0,
        (double x, double y, double z)? position = null,
        string materialColor = "Red")
    {
        var pos = position ?? (200, 100, 200);
        var (r, g, b) = materialColor.ToLower() switch
        {
            "red" => (0.8f, 0.1f, 0.1f),
            "green" => (0.1f, 0.8f, 0.1f),
            "blue" => (0.1f, 0.1f, 0.8f),
            "yellow" => (0.8f, 0.8f, 0.1f),
            _ => (0.5f, 0.5f, 0.5f)
        };

        var sb = new StringBuilder();
        
        sb.AppendLine("#usda 1.0");
        sb.AppendLine("(");
        sb.AppendLine("    defaultPrim = \"World\"");
        sb.AppendLine("    doc = \"F.EE Material Box Scene\"");
        sb.AppendLine("    metersPerUnit = 0.01");
        sb.AppendLine("    upAxis = \"Y\"");
        sb.AppendLine("    startTimeCode = 0");
        sb.AppendLine("    endTimeCode = 100");
        sb.AppendLine("    timeCodesPerSecond = 24");
        sb.AppendLine("    framesPerSecond = 24");
        sb.AppendLine(")");
        sb.AppendLine();
        
        sb.AppendLine("def Xform \"World\"");
        sb.AppendLine("{");
        
        // Materials scope
        sb.AppendLine("    def Scope \"Looks\"");
        sb.AppendLine("    {");
        sb.AppendLine($"        def Material \"{boxName}_Material\"");
        sb.AppendLine("        {");
        sb.AppendLine("            token outputs:surface.connect = </World/Looks/" + boxName + "_Material/Shader.outputs:surface>");
        sb.AppendLine();
        sb.AppendLine("            def Shader \"Shader\"");
        sb.AppendLine("            {");
        sb.AppendLine("                uniform token info:id = \"UsdPreviewSurface\"");
        sb.AppendLine($"                color3f inputs:diffuseColor = ({r}, {g}, {b})");
        sb.AppendLine("                float inputs:metallic = 0");
        sb.AppendLine("                float inputs:roughness = 0.4");
        sb.AppendLine("                token outputs:surface");
        sb.AppendLine("            }");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Box with material binding
        sb.AppendLine($"    def Cube \"{boxName}\" (");
        sb.AppendLine("        kind = \"component\"");
        sb.AppendLine("    )");
        sb.AppendLine("    {");
        sb.AppendLine($"        double size = {size}");
        sb.AppendLine($"        float3 xformOp:translate = ({pos.x}, {pos.y}, {pos.z})");
        sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:translate\"]");
        sb.AppendLine("        rel material:binding = </World/Looks/" + boxName + "_Material>");
        sb.AppendLine("    }");
        
        sb.AppendLine("}");
        
        return sb.ToString();
    }

    /// <summary>
    /// Get USDA content as UTF-8 byte array (required for file upload)
    /// </summary>
    public static byte[] ToBytes(string usdaContent)
    {
        return Encoding.UTF8.GetBytes(usdaContent);
    }

    /// <summary>
    /// Generate a test scene with multiple objects
    /// </summary>
    public static string GenerateTestScene()
    {
        var sb = new StringBuilder();
        
        sb.AppendLine("#usda 1.0");
        sb.AppendLine("(");
        sb.AppendLine("    defaultPrim = \"World\"");
        sb.AppendLine("    doc = \"F.EE Omniverse Connector Test Scene\"");
        sb.AppendLine("    metersPerUnit = 0.01");
        sb.AppendLine("    upAxis = \"Y\"");
        sb.AppendLine("    startTimeCode = 0");
        sb.AppendLine("    endTimeCode = 100");
        sb.AppendLine("    timeCodesPerSecond = 24");
        sb.AppendLine("    framesPerSecond = 24");
        sb.AppendLine(")");
        sb.AppendLine();
        
        sb.AppendLine("def Xform \"World\" (");
        sb.AppendLine("    kind = \"assembly\"");
        sb.AppendLine(")");
        sb.AppendLine("{");
        
        // Add several cubes in different positions
        var cubes = new[]
        {
            ("Cube1", 80.0, (0, 100, 0), (0.8f, 0.2f, 0.2f)),
            ("Cube2", 60.0, (150, 80, 0), (0.2f, 0.8f, 0.2f)),
            ("Cube3", 100.0, (-150, 120, 0), (0.2f, 0.2f, 0.8f)),
            ("Cube4", 70.0, (0, 90, 150), (0.8f, 0.8f, 0.2f))
        };

        foreach (var (name, size, (x, y, z), (r, g, b)) in cubes)
        {
            sb.AppendLine($"    def Cube \"{name}\" (");
            sb.AppendLine("        kind = \"component\"");
            sb.AppendLine("    )");
            sb.AppendLine("    {");
            sb.AppendLine($"        double size = {size}");
            sb.AppendLine($"        color3f[] primvars:displayColor = [({r}, {g}, {b})]");
            sb.AppendLine($"        float3 xformOp:translate = ({x}, {y}, {z})");
            sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:translate\"]");
            sb.AppendLine("    }");
            sb.AppendLine();
        }
        
        // Add a light
        sb.AppendLine("    def DistantLight \"Sun\"");
        sb.AppendLine("    {");
        sb.AppendLine("        float intensity = 1000");
        sb.AppendLine("        color3f color = (1.0, 1.0, 0.9)");
        sb.AppendLine("        float3 xformOp:rotateXYZ = (315, 45, 0)");
        sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:rotateXYZ\"]");
        sb.AppendLine("    }");
        
        sb.AppendLine("}");
        
        return sb.ToString();
    }

    /// <summary>
    /// Generate a scene with multiple cubes in a 3D grid with various colors
    /// </summary>
    /// <param name="cubeSize">Size of each cube</param>
    /// <param name="spacing">Spacing between cubes</param>
    /// <param name="numCubes">Number of cubes to generate</param>
    /// <returns>USDA content with specified number of cubes</returns>
    public static string GenerateMultipleCubesScene(
        double cubeSize = 30.0,
        double spacing = 100.0,
        int numCubes = 1000)
    {
        var sb = new StringBuilder();
        var random = new Random(42); // Fixed seed for consistent colors and positions
        
        // Calculate 3D grid dimensions (as cubic as possible)
        // For 1000 cubes: 10x10x10 = 1000 perfect!
        int gridSize = (int)Math.Ceiling(Math.Pow(numCubes, 1.0 / 3.0));
        int gridX = gridSize;
        int gridY = gridSize;
        int gridZ = gridSize;
        
        // USD header with default camera for Viewer
        sb.AppendLine("#usda 1.0");
        sb.AppendLine("(");
        sb.AppendLine("    defaultPrim = \"World\"");
        sb.AppendLine($"    doc = \"F.EE Multiple Cubes Scene - {numCubes} Cubes in 3D Grid\"");
        sb.AppendLine("    metersPerUnit = 0.01");
        sb.AppendLine("    upAxis = \"Y\"");
        sb.AppendLine("    kilogramsPerUnit = 1.0");
        sb.AppendLine("    startTimeCode = 0");
        sb.AppendLine("    endTimeCode = 100");
        sb.AppendLine("    timeCodesPerSecond = 24");
        sb.AppendLine("    framesPerSecond = 24");
        sb.AppendLine("    customLayerData = {");
        sb.AppendLine("        string cameraPath = \"/World/Camera\"");
        sb.AppendLine("    }");
        sb.AppendLine(")");
        sb.AppendLine();
        
        // Root Xform
        sb.AppendLine("def Xform \"World\" (");
        sb.AppendLine("    kind = \"assembly\"");
        sb.AppendLine(")");
        sb.AppendLine("{");
        
        // Physics Scene (disabled to allow animation)
        sb.AppendLine("    def PhysicsScene \"physicsScene\"");
        sb.AppendLine("    {");
        sb.AppendLine("        vector3f physics:gravityDirection = (0, -1, 0)");
        sb.AppendLine("        float physics:gravityMagnitude = 981");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Generate cubes in a 3D grid
        int cubeIndex = 0;
        for (int layerY = 0; layerY < gridY && cubeIndex < numCubes; layerY++)
        {
            for (int row = 0; row < gridZ && cubeIndex < numCubes; row++)
            {
                for (int col = 0; col < gridX && cubeIndex < numCubes; col++)
                {
                    cubeIndex++;
                    string cubeName = $"Cube_{cubeIndex:D4}";
                    
                    // Calculate 3D position (centered around origin) with small random variation
                    double baseX = (col - gridX / 2.0) * spacing;
                    double baseY = (layerY - gridY / 2.0) * spacing;
                    double baseZ = (row - gridZ / 2.0) * spacing;
                    
                    // Add small random offset to make it look more natural
                    // Keep offsets small so cubes don't overlap too much
                    double randomOffsetX = (random.NextDouble() - 0.5) * 20;
                    double randomOffsetY = (random.NextDouble() - 0.5) * 20;
                    double randomOffsetZ = (random.NextDouble() - 0.5) * 20;
                    
                    double x = baseX + randomOffsetX;
                    double y = baseY + randomOffsetY;
                    double z = baseZ + randomOffsetZ;
                    
                    // Generate varied colors (using invariant culture for USD compatibility)
                    double r = random.NextDouble() * 0.7 + 0.3;
                    double g = random.NextDouble() * 0.7 + 0.3;
                    double b = random.NextDouble() * 0.7 + 0.3;
                    
                    // Format numbers with invariant culture to ensure decimal points (not commas)
                    string colorStr = FormattableString.Invariant($"({r}, {g}, {b})");
                    string posStr = FormattableString.Invariant($"({x}, {y}, {z})");
                    
                    sb.AppendLine($"    def Cube \"{cubeName}\" (");
                    sb.AppendLine("        kind = \"component\"");
                    sb.AppendLine("    )");
                    sb.AppendLine("    {");
                    sb.AppendLine(FormattableString.Invariant($"        double size = {cubeSize}"));
                    sb.AppendLine($"        color3f[] primvars:displayColor = [{colorStr}]");
                    sb.AppendLine($"        float3 xformOp:translate = {posStr}");
                    sb.AppendLine("        float3 xformOp:rotateXYZ = (0, 0, 0)");
                    sb.AppendLine("        float3 xformOp:scale = (1, 1, 1)");
                    sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:translate\", \"xformOp:rotateXYZ\", \"xformOp:scale\"]");
                    sb.AppendLine();
                    sb.AppendLine("        # Physics properties (disabled to allow animation)");
                    sb.AppendLine("        bool physics:rigidBodyEnabled = 0");
                    sb.AppendLine("        bool physics:collisionEnabled = 0");
                    sb.AppendLine("    }");
                    sb.AppendLine();
                }
            }
        }
        
        // Ground plane (positioned at bottom of 3D cube)
        double groundY = -(gridY / 2.0) * spacing - 100;
        sb.AppendLine("    def Mesh \"GroundPlane\" (");
        sb.AppendLine("        kind = \"component\"");
        sb.AppendLine("    )");
        sb.AppendLine("    {");
        sb.AppendLine("        int[] faceVertexCounts = [4]");
        sb.AppendLine("        int[] faceVertexIndices = [0, 1, 2, 3]");
        sb.AppendLine(FormattableString.Invariant($"        point3f[] points = [(-2000, {groundY}, -2000), (-2000, {groundY}, 2000), (2000, {groundY}, 2000), (2000, {groundY}, -2000)]"));
        sb.AppendLine("        normal3f[] normals = [(0, 1, 0), (0, 1, 0), (0, 1, 0), (0, 1, 0)]");
        sb.AppendLine("        color3f[] primvars:displayColor = [(0.3, 0.3, 0.3)]");
        sb.AppendLine();
        sb.AppendLine("        # Static collision mesh");
        sb.AppendLine("        bool physics:collisionEnabled = 1");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Distant light
        sb.AppendLine("    def DistantLight \"DistantLight\" (");
        sb.AppendLine("        kind = \"component\"");
        sb.AppendLine("    )");
        sb.AppendLine("    {");
        sb.AppendLine("        float intensity = 500");
        sb.AppendLine("        color3f color = (1.0, 1.0, 0.745)");
        sb.AppendLine("        float angle = 0.53");
        sb.AppendLine("        float3 xformOp:rotateXYZ = (139, 44, 190)");
        sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:rotateXYZ\"]");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Dome light
        sb.AppendLine("    def DomeLight \"DomeLight\" (");
        sb.AppendLine("        kind = \"component\"");
        sb.AppendLine("    )");
        sb.AppendLine("    {");
        sb.AppendLine("        float intensity = 900");
        sb.AppendLine("        float3 xformOp:rotateXYZ = (270, 270, 0)");
        sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:rotateXYZ\"]");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Camera positioned to view the 3D cube from an angle
        // Position at distance to view entire 10x10x10 grid
        // IMPORTANT: Set as default render camera for Viewer compatibility
        sb.AppendLine("    def Camera \"Camera\" (");
        sb.AppendLine("        kind = \"component\"");
        sb.AppendLine("        prepend apiSchemas = [\"Preliminary_CameraAPI\"]");
        sb.AppendLine("    )");
        sb.AppendLine("    {");
        sb.AppendLine("        float2 clippingRange = (1, 10000000)");
        sb.AppendLine("        float focalLength = 25");
        sb.AppendLine("        float focusDistance = 2000");
        sb.AppendLine("        float fStop = 0");
        sb.AppendLine("        float horizontalAperture = 20.955");
        sb.AppendLine("        float verticalAperture = 15.2908");
        sb.AppendLine("        token projection = \"perspective\"");
        sb.AppendLine("        float3 xformOp:translate = (1200, 600, 1200)");
        sb.AppendLine("        float3 xformOp:rotateXYZ = (-25, 45, 0)");
        sb.AppendLine("        uniform token[] xformOpOrder = [\"xformOp:translate\", \"xformOp:rotateXYZ\"]");
        sb.AppendLine("    }");
        sb.AppendLine();
        
        // Set this camera as the render camera (for Viewer compatibility)
        sb.AppendLine("    # Set default render camera for Viewer");
        sb.AppendLine("    token omni:kit:cameraDefaultPrim = \"/World/Camera\"");
        
        sb.AppendLine("}");
        
        return sb.ToString();
    }
}
