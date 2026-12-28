# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]
### Added
- Add Transfer expression to deform the mesh along with a blend shape of another renderer.

### Changed

### Deprecated

### Removed

### Fixed

### Security

## [1.2.1] - 2026-05-16
### Fixed
- Suppress warnings with the latest version of NDMF.

## [1.2.0] - 2026-05-10
### Changed
- Allow multiple components for the same renderer.
- Suggest unique name for new shape.
- Improve performance.

### Fixed
- BlendShapeFilterByMaskExpression was not correctly handling meshes with multiple submeshes.
- Mesh replacement was not being correctly observed in the preview.
- The preview was refreshing unnecessarily.
- The preview did not respect meshes from upstream nodes.
- The preview trace was flooded with PublishedValue traces.

## [1.1.0] - 2026-04-22
### Changed
- Improve BlendShapeFilterByAxisExpression editor.

### Fixed
- Components with invalid configurations were not destroyed.

## [1.0.0] - 2025-10-11

## [0.2.0] - 2025-10-11
### Added
- Display blend shape names in the Animation Window.

## [0.1.0] - 2025-10-09
### Added
- Support non-VRChat project.

### Removed
- Remove unnecessary dependency to VRChat SDK.

### Fixed
- Blend shapes and frames couldn't be reordered.

## [0.0.1] - 2025-10-07
### Added
- Initial release.
