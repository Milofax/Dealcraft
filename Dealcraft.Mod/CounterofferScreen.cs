using System;
using Il2CppScheduleOne.Economy;
using Il2CppScheduleOne.Messaging;
using Il2CppScheduleOne.NPCs;
using Il2CppScheduleOne.UI.Phone;
using Il2CppScheduleOne.UI.Phone.Messages;

namespace Dealcraft;

/// <summary>
/// Finds the customer behind the open counteroffer screen. Nothing here writes
/// to the game: it reads the phone's own UI state and the customer registry.
/// </summary>
internal static class CounterofferScreen
{
    /// <summary>
    /// The customer whose counteroffer screen is open, or null when none is open
    /// or no unlocked customer owns it.
    /// </summary>
    /// <remarks>
    /// Whose offer it is, and nothing else. A player who opened the screen has
    /// taken the offer over, whether or not anything is filled in yet.
    /// </remarks>
    public static Customer Look()
    {
        try
        {
            if (!MessagesApp.InstanceExists)
            {
                return null;
            }

            MessagesApp app = MessagesApp.Instance;
            CounterofferInterface screen = app == null ? null : app.CounterofferInterface;
            if (screen == null || !screen.IsOpen)
            {
                return null;
            }

            MSGConversation conversation = screen.conversation;
            return conversation is null ? null : FindCustomerBehind(conversation);
        }
        catch (Exception)
        {
            // A screen that closes, or a customer that despawns, between two of
            // the reads above lands here rather than in the game's update loop.
            return null;
        }
    }

    /// <summary>
    /// Match a conversation to its customer. No vanilla member points from a
    /// conversation back to a customer, so the customers are asked instead.
    /// </summary>
    private static Customer FindCustomerBehind(MSGConversation conversation)
    {
        Il2CppSystem.Collections.Generic.List<Customer> customers = Customer.UnlockedCustomers;
        if (customers is null)
        {
            return null;
        }

        for (int i = 0; i < customers.Count; i++)
        {
            Customer customer = customers[i];
            if (customer == null)
            {
                continue;
            }

            NPC npc = customer.NPC;
            if (npc == null)
            {
                continue;
            }

            MSGConversation theirs = npc.MSGConversation;
            if (theirs is not null && theirs.Pointer == conversation.Pointer)
            {
                return customer;
            }
        }

        return null;
    }
}
