// -----------------------------------------------------------------------
// <copyright file="Speaker.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.IO;
using LabApi.Features.Wrappers;
using LabApiExtensions.FakeExtension;
using SecretLabNAudio.Core;
using SecretLabNAudio.Core.Extensions;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using YamlDotNet.Serialization;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Speaker")]
    public sealed class Speaker : ServerDefinition<Speaker.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Speaker";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Speaker;

        [GitBookPage("Blocks/Definitions/Speaker/Server")]
        public sealed class Server : ServerObject
        {
            /// <summary>
            /// Gets the <see cref="AudioPlayer"/> instance associated with this speaker.
            /// </summary>
            #pragma warning disable CS8618
            [YamlIgnore]
            public AudioPlayer Player { get; private set; }
            #pragma warning restore CS8618

            /// <summary>
            /// Gets or sets the volume of the speaker, expressed as a percentage between 0 and 100.
            /// </summary>
            /// <value>A <see cref="float"/> representing the volume percentage.</value>
            [YamlMember(Alias = "Volume")]
            [BinaryProperty(Name = "Volume")]
            [ToolGunSetting("Volume", Min = 0f, Max = 100f)]
            [BlockyBlock(
                "speaker_volume",
                GenerateGet = false,
                SetName = "speaker_set_volume",
                UnityTooltip = "Set the volume of the speaker as a percentage from 0 to 100.",
                UnityExplanation = "0 is silent, 100 is full. Values outside the range are clamped by the game.",
                UnityMessage = "Set Volume of Speaker: %1 → %2",
                UnityArgs = "volume=Number:100:0:100")
            ]
            public float Volume
            {
                get;
                set
                {
                    field = value;
                    Player?.Speaker.Volume = value / 100;
                }
            } = 100f;

            /// <summary>
            /// Gets or sets a value indicating whether the speaker uses spatial audio.
            /// When <see langword="true"/>, audio volume and panning are affected by the listener's position.
            /// </summary>
            /// <value><see langword="true"/> if spatial audio is enabled; otherwise, <see langword="false"/>.</value>
            [YamlMember(Alias = "IsSpatial")]
            [BinaryProperty(Name = "IsSpatial")]
            [ToolGunSetting("Spatial", Key = "Spatial")]
            [BlockyBlock(
                "speaker_is_spatial",
                GenerateGet = false,
                SetName = "speaker_set_is_spatial",
                UnityTooltip = "Toggle whether the speaker uses spatial audio. When enabled, volume and panning are affected by the listener's position.",
                UnityExplanation = "Spatial sound fades with distance and pans by direction.\nDisable for global music and announcements.",
                UnityMessage = "Set Spatial of Speaker: %1 → %2",
                UnityArgs = "isSpatial=Checkbox:false")
            ]
            public bool IsSpatial
            {
                get;
                set
                {
                    field = value;
                    Player?.Speaker.IsSpatial = value;
                }
            }

            /// <summary>
            /// Gets or sets the minimum distance at which the speaker begins to attenuate for spatial audio.
            /// Within this distance, audio plays at full volume.
            /// </summary>
            /// <value>A <see cref="float"/> representing the minimum distance in world units.</value>
            /// <remarks>
            /// Only used if <see cref="IsSpatial"/> is true.
            /// </remarks>
            [YamlMember(Alias = "MinDistance")]
            [BinaryProperty(Name = "MinDistance")]
            [ToolGunSetting("Min Distance", Min = 0f, Max = 100f)]
            [BlockyBlock(
                "speaker_min_distance",
                GenerateGet = false,
                SetName = "speaker_set_min_distance",
                UnityTooltip = "Set the minimum distance at which spatial audio begins to attenuate. Within this range audio plays at full volume.",
                UnityExplanation = "Inside this radius there is no falloff.\nRaise it for large rooms so nearby audio stays loud.",
                UnityMessage = "Set Min Distance of Speaker: %1 → %2",
                UnityArgs = "minDistance=Number:1")
            ]
            public float MinDistance
            {
                get;
                set
                {
                    field = value;
                    Player?.Speaker.MinDistance = value;
                }
            } = 1f;

            /// <summary>
            /// Gets or sets the maximum distance at which the speaker can be heard for spatial audio.
            /// Beyond this distance, audio is inaudible.
            /// </summary>
            /// <value>A <see cref="float"/> representing the maximum distance in world units.</value>
            [YamlMember(Alias = "MaxDistance")]
            [BinaryProperty(Name = "MaxDistance")]
            [ToolGunSetting("Max Distance", Min = 0f, Max = 100f)]
            [BlockyBlock(
                "speaker_max_distance",
                GenerateGet = false,
                SetName = "speaker_set_max_distance",
                UnityTooltip = "Set the maximum distance at which the speaker can be heard. Beyond this range audio is inaudible.",
                UnityExplanation = "Sound fades between min and max distance, then cuts out.\nLower it to contain audio to one area.",
                UnityMessage = "Set Max Distance of Speaker: %1 → %2",
                UnityArgs = "maxDistance=Number:10")
            ]
            public float MaxDistance
            {
                get;
                set
                {
                    field = value;
                    Player?.Speaker.MaxDistance = value;
                }
            } = 10f;

            /// <summary>
            /// Gets or sets a value indicating whether the speaker loops its audio.
            /// </summary>
            /// <value><see langword="true"/> if the audio should loop; otherwise, <see langword="false"/>.</value>
            [YamlMember(Alias = "Loop")]
            [BinaryProperty(Name = "Loop")]
            [ToolGunSetting("Loop")]
            [BlockyBlock(
                "speaker_loop",
                GenerateGet = false,
                SetName = "speaker_set_loop",
                UnityTooltip = "Toggle whether the speaker loops its audio playback.",
                UnityExplanation = "Looping restarts the clip automatically for ambience and alarms.",
                UnityMessage = "Set Loop of Speaker: %1 → %2",
                UnityArgs = "loop=Checkbox:false")
            ]
            public bool Loop { get; set; }

            /// <summary>
            /// Gets or sets the ID of the underlying <see cref="AudioPlayer"/>.
            /// </summary>
            /// <value>A <see cref="byte"/> representing the speaker's ID.</value>
            [YamlIgnore]
            public byte Id
            {
                get => Player.Id;
                set => Player.Id = value;
            }

            /// <summary>
            /// Gets or sets the file path of the audio file this speaker will play.
            /// Used as the default path when calling <see cref="Play(string)"/> with no argument.
            /// </summary>
            /// <value>A <see cref="string"/> containing the absolute path to the audio file.</value>
            [YamlMember(Alias = "Path")]
            [BinaryProperty(Name = "Path")]
            [ToolGunSetting("Path", MaxLength = 256)]
            [BlockyBlock(
                "speaker_path",
                GenerateGet = false,
                SetName = "speaker_set_path",
                UnityTooltip = "Set the file path of the audio file this speaker will play. Used as the default path when Play is called with no argument.",
                UnityExplanation = "The default clip for this speaker. Play with an empty file uses this path.",
                UnityMessage = "Set Path of Speaker: %1 → %2",
                UnityArgs = "path=Text:")
            ]
            public string Path { get; set; } = string.Empty;

            /// <summary>
            /// Sets an individual player's perceived volume for this speaker using a fake sync var,
            /// without affecting the volume heard by other players.
            /// </summary>
            /// <param name="player">The <see cref="Player"/> to set the volume for.</param>
            /// <param name="volume">The volume as a percentage (0 - 100) to send to the player.</param>
            public void SetPlayerVolume(Player player, float volume)
                => player.SendFakeSyncVar(Player.Speaker.Base, 128ul, volume / 100);

            /// <summary>
            /// Begins audio playback on this speaker. If no <paramref name="filepath"/> is provided,
            /// playback uses the value of <see cref="Path"/>. If a filepath is provided, it must point
            /// to an existing file.
            /// </summary>
            /// <param name="filepath">The absolute path to the audio file to play. If <see langword="null"/> or empty, falls back to <see cref="Path"/>.</param>
            [BlockyBlock(
                "speaker_play",
                UnityTooltip = "Begin audio playback. If a filepath is provided it overrides the speaker's default Path.",
                UnityExplanation = "Starts the clip, optionally swapping to filepath first.\nCall Pause to halt without resetting.",
                UnityMessage = "Play Speaker: %1  File: %2",
                UnityArgs = "filepath=Text:")
            ]
            public void Play(string filepath = null!)
            {
                if (string.IsNullOrEmpty(filepath))
                {
                    Player.UseFile(Path, Loop, Volume / 100);
                }
                else if (File.Exists(filepath))
                {
                    Player.UseFile(filepath, Loop, Volume / 100);
                }
            }

            /// <summary>
            /// Pauses audio playback on this speaker.
            /// </summary>
            [BlockyBlock(
                "speaker_pause",
                UnityTooltip = "Pause audio playback on this speaker.",
                UnityExplanation = "Freezes the clip in place. Resume continues from the same spot.",
                UnityMessage = "Pause Speaker: %1")
            ]
            public void Pause()
                => Player.IsPaused = true;

            /// <summary>
            /// Resumes audio playback on this speaker if it was previously paused.
            /// </summary>
            [BlockyBlock(
                "speaker_unpause",
                UnityTooltip = "Resume audio playback on this speaker if it was previously paused.",
                UnityExplanation = "Continues a paused clip. Does nothing when already playing.",
                UnityMessage = "Resume Speaker: %1")
            ]
            public void Unpause()
                => Player.IsPaused = false;

            internal bool IsLocalFile(string path = null!)
            {
                if (string.IsNullOrEmpty(path))
                {
                    if (System.IO.Path.IsPathRooted(Path))
                        return false;
                }
                else if (System.IO.Path.IsPathRooted(path))
                    return false;
                    
                return true;
            }

            /// <inheritdoc/>
            public override ObjectType ObjectType { get; set; } = ObjectType.Speaker;

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                SpeakerSettings settings = new()
                {
                    IsSpatial = IsSpatial,
                    Volume = Volume / 100,
                    MaxDistance = MaxDistance,
                    MinDistance = MinDistance
                };

                Player = AudioPlayer.Create(1, settings);
                if (!string.IsNullOrEmpty(Path))
                {
                    if (IsLocalFile(Path))
                    {
                        Player.UseFile(System.IO.Path.Combine(Main.Instance.Config?.AudioPath, Path), Loop);
                    }
                    else
                        Player.UseFile(Path, Loop);
                }

                base.SpawnObject(schematic, serializable);
                SetWorldTransform(schematic);
                Object = new();
                Object.transform.SetPositionAndRotation(Position, Rotation);
                Object.transform.localScale = Scale;
                SelectionProxyHelper.AddTrigger(Object);
                Player.Speaker.Position = Position;
                Player.Speaker.Rotation = Rotation;
                Player.Speaker.Scale = Scale;
                NetId = Player.Speaker.Base.netId;
            }

            /// <inheritdoc/>
            public override void DestroyObject(SchematicData schematic)
            {
                Player?.Destroy();
                SelectionProxyHelper.DestroyProxy(this);
                base.DestroyObject(schematic);
            }
            public void SpawnObject(SchematicData schematic)
            {
                SpeakerSettings settings = new()
                {
                    IsSpatial = IsSpatial,
                    Volume = Volume / 100,
                    MaxDistance = MaxDistance,
                    MinDistance = MinDistance
                };

                Player = AudioPlayer.Create(1, settings);
                if (!string.IsNullOrEmpty(Path))
                {
                    if (IsLocalFile(Path))
                    {
                        Player.UseFile(System.IO.Path.Combine(Main.Instance.Config?.AudioPath, Path), Loop);
                    }
                    else
                        Player.UseFile(Path, Loop);
                }
                
                SetWorldTransform(schematic);
                Object = new();
                Object.transform.SetPositionAndRotation(Position, Rotation);
                Object.transform.localScale = Scale;
                SelectionProxyHelper.AddTrigger(Object);
                Player.Speaker.Position = Position;
                Player.Speaker.Rotation = Rotation;
                Player.Speaker.Scale = Scale;
                NetId = Player.Speaker.Base.netId;
            }
        }
    }
}