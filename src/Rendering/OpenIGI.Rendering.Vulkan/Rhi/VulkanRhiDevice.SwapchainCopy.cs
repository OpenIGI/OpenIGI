using OpenIGI.Rendering.Rhi;

namespace OpenIGI.Rendering.Vulkan.Rhi;

/// <summary>Copies out of a swapchain image into another format, which on Metal needs a step between.</summary>
internal sealed unsafe partial class VulkanRhiDevice
{
    private VulkanRhiTexture? _swapchainScratch;

    /// <summary>Whether a copy has to go through a texture of the source's own format first.</summary>
    /// <param name="portability">Whether the adapter is MoltenVK's.</param>
    /// <param name="fromSwapchain">Whether the source is a swapchain image.</param>
    /// <param name="from">The source's format.</param>
    /// <param name="to">The destination's format.</param>
    /// <returns><see langword="true"/> where the direct copy cannot be trusted.</returns>
    /// <remarks>
    /// Measured on MoltenVK 1.4.0: copied straight into the sRGB form of its format, a swapchain image gives the picture
    /// it held some frames before, the interface included. The frosted glass then blurred its own earlier self, differently
    /// for each of the three images, and flickered one frame in three. Copied in its own format it gives this frame's, and
    /// so does the same change of format out of any other texture.
    /// </remarks>
    internal static bool NeedsScratch(bool portability, bool fromSwapchain, RhiTextureFormat from, RhiTextureFormat to) =>
        portability && fromSwapchain && from != to;

    /// <summary>Whether a copy between two textures has to go through <see cref="SwapchainScratch"/>.</summary>
    /// <param name="from">The source.</param>
    /// <param name="to">The destination.</param>
    /// <returns><see langword="true"/> where it has to.</returns>
    internal bool CopiesThroughScratch(VulkanRhiTexture from, VulkanRhiTexture to) =>
        NeedsScratch(_device.Capabilities.PortabilitySubset, from.IsSwapchainImage, from.Format, to.Format);

    /// <summary>The texture a swapchain image is copied into as it stands.</summary>
    /// <param name="image">The swapchain image.</param>
    /// <returns>A texture of its size and format.</returns>
    /// <remarks>One serves every frame: the queue runs them in order, and each copy is behind a barrier.</remarks>
    internal VulkanRhiTexture SwapchainScratch(VulkanRhiTexture image) =>
        _swapchainScratch ??= (VulkanRhiTexture)CreateTexture(new RhiTextureDescriptor(
            image.Width,
            image.Height,
            image.Format,
            RhiTextureUsage.CopySource | RhiTextureUsage.CopyDestination,
            Label: "swapchain.scratch"));

    /// <summary>Lets the scratch go, once the device is idle: the swapchain it was sized for has gone.</summary>
    private void ReleaseSwapchainScratch()
    {
        _swapchainScratch?.Dispose();
        _swapchainScratch = null;
    }
}
