using System.Runtime.CompilerServices;

// Serialized wiring fields are internal so the editor scene builder and tests can assign them explicitly
// (compile-checked) without exposing them as public gameplay API.
[assembly: InternalsVisibleTo("TeachingAndLearning.UniformMotionVR.Editor")]
[assembly: InternalsVisibleTo("TeachingAndLearning.UniformMotionVR.XR")]
[assembly: InternalsVisibleTo("TeachingAndLearning.UniformMotionVR.Tests.EditMode")]
[assembly: InternalsVisibleTo("TeachingAndLearning.UniformMotionVR.Tests.PlayMode")]
