using System.IO;
using VectorCockpit;

internal static class JournalChecks
{
    internal static void Run(string profile)
    {
        Directory.CreateDirectory(profile);
        var path=Path.Combine(profile,"Game.log");
        var reader=new GameJournal(path);
        const string start="<2026-12-21T12:00:00.123Z> [Notice] ";
        void Append(string line)=>File.AppendAllText(path,start+line+"\n");
        void Verify(bool ok,string test){
            if(!ok)throw new Exception(test);
            Console.WriteLine("PASS journal "+test);
        }
        Verify(reader.Read("TestPilot").status=="Log unavailable","missing log harmless");
        Append("<CLoginSession> handle[TestPilot]");
        Append("<AttachmentReceived> Player[OtherPilot] Attachment[arm_30, unrelated, 30] Status[persistent] Port[Armor_Helmet]");
        Append("<AttachmentReceived> Player[TestPilot] Attachment[sidearm_22, light_pistol, 22] Status[persistent] Port[wep_sidearm]");
        Append("<Vehicle Control Flow> CVehicleMovementBase::ClearDriver: Local client node [1] releasing control token for 'Test_Ship_88292' [88]");
        Verify(reader.Read("OtherPilot").equipment.Length==0,"mismatched login ignored");
        var log=reader.Read("TestPilot");
        Verify(log.equipment.Length==1 && log.equipment[0].value=="light pistol" && log.flights.Single().value=="Test Ship","local equipment and vehicle without IDs");
        File.AppendAllText(path,start+"<AttachmentReceived> Player[TestPilot] Attachment[sidearm_22, light_pistol, 22] Status[persistent] Port[weapon_attach_");
        Verify(reader.Read("TestPilot").equipment.Single().label=="Sidearm","no partial records");
        File.AppendAllText(path,"hand_right]\n");
        Verify(reader.Read("TestPilot").equipment.Single().label=="Right hand","draw moves a single item");
        Append("<StoreItem> Request[2] store 'sidearm_22' [22] by 'TestPilot' [88]");
        Append("<Notification> Added notification \"Minor Injury Detected - Left Leg - Tier 3\"");
        Append("<Player Selected Quantum Target - Local> | TEST_Ship_123[12]|CSCItemNavigation::OnPlayerSelectedQuantumTarget|Player has selected point Example");
        Append("<Calculate Route> | Other_Ship_543[35]|CSCItemNavigation::CalculateRoute|Successfully calculated route to Example fuel estimate 12345");
        Append("<Calculate Route> | TEST_Ship_123[12]|CSCItemNavigation::CalculateRoute|Successfully calculated route to Example fuel estimate 6.25");
        Append("<Quantum Drive Arrived - Arrived at Final Destination> | TEST_Ship_123[12]|CSCItemNavigation::OnQuantumDriveArrived|Quantum Drive has arrived at final destination");
        log=reader.Read("TestPilot");
        Verify(log.equipment.Length==0 && log.injuries.Single().value=="Tier 3","store and synthetic injury");
        Verify(log.flights.Length==4 && log.flights[0].label=="Quantum arrival" && log.flights[1].value=="6.25","route estimate matched to locally selected ship");
        Verify(log.flights[0].value=="Example"&&log.flights[2].value=="Example","route and arrival name the chosen point, not the ship");
        foreach(var (point,shown) in new[]{("LOC_RR_S2_L4","LOC RR S2 L4"),("123456789012",""),("PartyMemberMarker_123456789012","PartyMemberMarker"),("sand_red_{15005FA9-44EE-42E4-A56B-CCD860C68B27}.socpak","sand red")}){
            Append("<Player Selected Quantum Target - Local> | TEST_Ship_123[12]|CSCItemNavigation::OnPlayerSelectedQuantumTarget|Player has selected point "+point+" as their destination, routing locally");
            Verify(reader.Read("TestPilot").flights[0].value==shown,"quantum point without IDs: "+shown);
        }
        const string exit="<QT Replica Abort In Flight> [QuantumDrive][AbortNotice] From state: Flight_In_Progress LastExitReason: ";
        Append("<QT Abort Reason Engage Toggle> [QuantumDrive][AbortNotice] Engage toggled during QT. Drive: 5550001 Vehicle: 5550002");
        Append(exit+"End of Journey ArrivalFailureFlags: 0 Drive: 5550001");
        Append(exit+"End of Journey ArrivalFailureFlags: 0 Drive: 5550001");
        Append("<QT Abort Reason Spool Changed> [QuantumDrive][AbortNotice] Spool status changed in QT. New: Off");
        Append(exit+"End of Journey ArrivalFailureFlags: 0 Drive: 5550001");
        Append("<QT Abort Reason Engage Toggle> [QuantumDrive][AbortNotice] Engage toggled during QT.");
        Append(exit+"Interdiction Jammer Nearby ArrivalFailureFlags: 0 Drive: 5550001");
        Append(exit+"Interdiction Jammer Nearby ArrivalFailureFlags: 0 Drive: 5550001");
        log=reader.Read("TestPilot");
        Verify(string.Join("|",log.flights.Take(5).Select(f=>f.value))=="Possible interdiction|Cancelled|Drive shut down|Unknown reason|Cancelled"&&
            log.flights.Take(5).All(f=>f.label=="Jump cut short"),"interrupted jumps keep a plain reason without IDs");
        const string one="2d87d0ba-ce11-4afa-a33f-301de5cb88c1",two="3384395a-1388-46fa-b570-2fb0868a3f2d",three="b05b4fa7-b878-45a3-bb7d-9058bb17967d",four="cbed86a2-7092-4b2f-b1ff-23d35a6a3603";
        void Notice(string text,string id,string step="")=>Append($"<SHUDEvent_OnNotification> Added notification \"{text}: \" [97] to queue. New queue size: 1, MissionId: [{id}], ObjectiveId: [{step}] [Team_CoreGameplayFeatures][Missions][Comms]");
        Notice("Contract Shared: Offer from OtherPilot","00000000-0000-0000-0000-000000000000");
        Notice("Contract Accepted:  Clear the <EM2>wreck</EM2>",one);
        Notice("New Objective: Go to the wreck",one,"a1");
        Notice("New Objective: Deliver <EM2>0</EM2>/<EM2>12</EM2> SCU of Iron to Port",one,"dropoff_b2_0");
        File.AppendAllText(path,start+"<SHUDEvent_OnNotification> Added notification \"Objective Complete: Go to the wreck\n<2026-12-21T12:00:00.123Z> : \" [98] to queue. New queue size: 2, MissionId: ["+one+"], ObjectiveId: [a1] [Team]\n");
        Notice("Contract Accepted:  Haul cargo",two);
        Notice("Contract Accepted:  Haul cargo",three);
        Notice("New Objective: Return to base",four,"z9");
        Append($"<EndMission> Ending mission for player. MissionId[{three}] Player[OtherPilot] PlayerId[12] CompletionType[Abandon] Reason[Player left]");
        log=reader.Read("TestPilot");
        Verify(string.Join("|",log.contracts.Select(c=>c.title+","+c.state+","+c.done+"/"+c.total+","+string.Join("+",c.open)))==
            "Accepted earlier,Active,0/1,Return to base|Haul cargo,Active,0/0,|Haul cargo,Active,0/0,|Clear the wreck,Active,1/2,Deliver 12 SCU of Iron to Port","contracts keep wrapped objectives and skip shared offers");
        Append($"<EndMission> Ending mission for player. MissionId[{three}] Player[TestPilot] PlayerId[12] CompletionType[Abandon] Reason[Player left]");
        Append($"<MissionEnded> Received MissionEnded push message for: mission_id {one} - mission_state MISSION_STATE_COMPLETED [Team_GameServices][Missions]");
        Notice("Contract Failed: Haul cargo",two);
        Notice("Objective Withdrawn: Return to base",four,"z9");
        log=reader.Read("TestPilot");
        Verify(string.Join("|",log.contracts.Select(c=>c.title+","+c.state+","+c.open.Length))=="Accepted earlier,Active,0|Haul cargo,Failed,0|Clear the wreck,Complete,0|Haul cargo,Abandoned,0","contract endings match the right contract");
        Verify(log.contracts.All(c=>(c.state=="Active")==(c.ended==null)),"only ended contracts carry an end time");
        Verify(!System.Text.Json.JsonSerializer.Serialize(log).Contains("ce11-4afa")&&!System.Text.Json.JsonSerializer.Serialize(log).Contains("OtherPilot"),"contract IDs and other players stay in the reader");
        Append("<CLoginSession> handle[OtherPilot]");
        Verify(reader.Read("TestPilot") is {flights.Length:0,contracts.Length:0},"account change clears history");
        Append("<AccountLoginCharacterStatus_Character> example - name TestPilot - state STATE_CURRENT");
        Append("<AttachmentReceived> Player[TestPilot] Attachment[gear_44, test_helmet, 44] Status[persistent] Port[Armor_Helmet]");
        Append("<Vehicle Control Flow> CVehicleMovementBase::ClearDriver: Local client node [1] releasing control token for 'Test_Ship_88292' [88]");
    }
}
