// -----------------------------------------------------------------------
// <copyright file="Phone.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles.Voice.LandlinePhones;
using System.Collections.Generic;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using YamlDotNet.Serialization;
using static PlayerRoles.Voice.LandlinePhones.LandlineCallManager;
using static PlayerRoles.Voice.LandlinePhones.LandlinePhone;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Phone")]
    public sealed class Phone : ServerDefinition<Phone.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Phone";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Phone;

        [GitBookPage("Blocks/Definitions/Phone/Server")]
        public sealed class Server : ServerObject
        {
            /// <summary>
            /// The instantiated in game landline phone.
            /// </summary>
            [YamlIgnore]
            public LandlinePhone? Base { get; private set; }

            /// <inheritdoc/>
            public override ObjectType ObjectType => ObjectType.Phone;

            /// <summary>
            /// Gets or sets the current phone state.
            /// </summary>
            [YamlIgnore]
            [ToolGunSetting("State")]
            [BlockyBlock(
                "phone_state",
                UnityTooltip = "The current phone state.",
                UnityExplanation = "The current phone state.")
            ]
            public PhoneState State
            {
                get => Base?.CurState ?? PhoneState.Idle;
                set => Base?.CurState = value;
            }

            /// <summary>
            /// Gets or sets the name shown for this phone.
            /// </summary>
            [YamlIgnore]
            [ToolGunSetting("Phone Name", Key = "Name", MaxLength = 64)]
            public string PhoneName
            {
                get => Base?.PhoneName ?? string.Empty;
                set => Base?.PhoneName = value;
            }

            /// <summary>
            /// Gets the player currently using the phone.
            /// </summary>
            /// <remarks>Can return null if <see cref="Base"/> is null or a player wasn't found.</remarks>
            public Player? CurrentUser => Player.Get(LandlineCallManager.ServerGetPhoneUsers(Base));

            /// <summary>
            /// Gets all the players currently in a call.
            /// </summary>
            public List<Player> PlayersInCall
            {
                get
                {
                    List<Player> players = [];

                    foreach (PhoneUser user in LandlineCallManager.ServerPhoneUsers)
                    {
                        Player? player = Player.Get(user.Player);
                        if (player == null)
                        {
                            LogManager.Warn($"Could not resolve a Player for phone user {user.Player}.");
                            continue;
                        }

                        players.Add(player);
                    }

                    return players;
                }
            }

            /// <summary>
            /// Disconnects the phone from the current call.
            /// </summary>
            [BlockyBlock(
                "phone_disconnect",
                UnityTooltip = "Disconnects this phone from the current call.",
                UnityExplanation = "Disconnects this phone from the current call.")
            ]
            public void Disconnect()
            {
                State = PhoneState.Disconnected;
                Base?._cooldownSw.Restart();
            }

            /// <summary>
            /// Connects the phone to the current call.
            /// </summary>
            [BlockyBlock(
                "phone_connect",
                UnityTooltip = "Connects this phone to the current call.",
                UnityExplanation = "Connects this phone to the current call.")
            ]
            public void Connect()
            {
                State = PhoneState.InCall;
                Base?.ServerConfirmUsage();
            }

            /// <summary>
            /// Dials the given phone.
            /// </summary>
            /// <param name="phone">The phone to dial.</param>
            public void DialPhone(LandlinePhone phone)
            {
                State = PhoneState.DialingOut;
                phone.CurState = PhoneState.Ringing;
            }

            /// <summary>
            /// Dials the given phone.
            /// </summary>
            /// <param name="phone">The phone to dial.</param>
            public void DialPhone(Server phone)
            {
                State = PhoneState.DialingOut;
                phone.State = PhoneState.Ringing;
            }

            /// <summary>
            /// Dials every phone in the given collection except this one.
            /// </summary>
            /// <param name="phones">The phones to dial.</param>
            public void DialPhones(IEnumerable<LandlinePhone> phones)
            {
                State = PhoneState.DialingOut;
                foreach (LandlinePhone phone in phones)
                {
                    if (phone == Base)
                        continue;

                    phone.CurState = PhoneState.Ringing;
                }
            }

            /// <summary>
            /// Dials every phone in the given collection except this one.
            /// </summary>
            /// <param name="phones">The phones to dial.</param>
            public void DialPhones(IEnumerable<Server> phones)
            {
                State = PhoneState.DialingOut;
                foreach (Server phone in phones)
                {
                    if (phone == this)
                        continue;

                    phone.State = PhoneState.Ringing;
                }
            }

            /// <summary>
            /// Dials every phone.
            /// </summary>
            [BlockyBlock(
                "phone_dialevery",
                UnityTooltip = "Dials every phone.",
                UnityExplanation = "Dials every phone.")
            ]
            public void DialAllPhones()
            {
                State = PhoneState.DialingOut;
                foreach (LandlinePhone phone in AllInstances)
                {
                    if (phone == Base)
                        continue;

                    phone.CurState = PhoneState.Ringing;
                }
            }

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                if (PrefabHelper.Phone == null)
                {
                    LogManager.Warn($"Failed to spawn phone for schematic '{schematic.FileName}' because the prefab was not found");
                    return;
                }

                Base = UnityEngine.Object.Instantiate(PrefabHelper.Phone);
                Object = Base.gameObject;
                NetworkServer.UnSpawn(Object);
                SetWorldTransform(schematic);
                Object.transform.localScale = Scale;
                NetworkServer.Spawn(Object);
                NetId = Base.netId;
                Base.PhoneName = serializable.Name;
                base.SpawnObject(schematic, serializable);
            }
        }
    }
}