using OpenIGI.Rendering.Rhi;
using OpenIGI.Rendering.Vulkan.Rhi;
using Xunit;

namespace OpenIGI.Rendering.Vulkan.Tests;

/// <summary>Which copies go through a texture between: those out of a swapchain image into another format, on MoltenVK.</summary>
public sealed class SwapchainCopyTests
{
    [Theory]
    [InlineData(true, true, RhiTextureFormat.Bgra8UnormSrgb, true)]
    [InlineData(true, true, RhiTextureFormat.Bgra8Unorm, false)]
    [InlineData(true, false, RhiTextureFormat.Bgra8UnormSrgb, false)]
    [InlineData(false, true, RhiTextureFormat.Bgra8UnormSrgb, false)]
    public void Only_a_swapchain_image_changing_format_on_metal_takes_the_extra_step(
        bool portability, bool swapchain, RhiTextureFormat to, bool expected) =>
        Assert.Equal(expected, VulkanRhiDevice.NeedsScratch(portability, swapchain, RhiTextureFormat.Bgra8Unorm, to));
}
