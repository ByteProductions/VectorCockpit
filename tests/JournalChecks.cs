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
        Append("<CLoginSession> handle[OtherPilot]");
        Verify(reader.Read("TestPilot").flights.Length==0,"account change clears history");
        Append("<AccountLoginCharacterStatus_Character> example - name TestPilot - state STATE_CURRENT");
        Append("<AttachmentReceived> Player[TestPilot] Attachment[gear_44, test_helmet, 44] Status[persistent] Port[Armor_Helmet]");
        Append("<Vehicle Control Flow> CVehicleMovementBase::ClearDriver: Local client node [1] releasing control token for 'Test_Ship_88292' [88]");
    }
}
