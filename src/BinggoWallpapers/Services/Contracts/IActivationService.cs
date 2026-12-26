// Copyright (c) hippieZhou. All rights reserved.

namespace BinggoWallpapers.Services.Contracts;

public interface IActivationService
{
    Task ActivateAsync(object activationArgs);
}
