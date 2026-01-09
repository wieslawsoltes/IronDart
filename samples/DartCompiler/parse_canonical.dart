import 'dart:io';
import 'dart:typed_data';

void main() {
  final file = File('hello.dill');
  final bytes = file.readAsBytesSync();
  final size = bytes.length;
  final data = ByteData.sublistView(Uint8List.fromList(bytes));
  
  // canonical names at 7795604
  final offset = 7795604;
  print('=== Canonical Names at $offset ===');
  print('First 100 bytes: ${bytes.sublist(offset, offset + 100)}');
  
  // The structure appears to be:
  // UInt32BE count
  // UInt32BE[] offsets (count+1 entries for end markers)
  // UTF8 name data
  
  final count = data.getUint32(offset, Endian.big);
  print('Count (UInt32BE): $count');
  
  // Read offsets
  final offsets = <int>[];
  for (int i = 0; i <= count; i++) {
    offsets.add(data.getUint32(offset + 4 + i * 4, Endian.big));
  }
  print('Offsets: $offsets');
  
  // UTF8 data starts after offsets
  final utf8Start = offset + 4 + (count + 1) * 4;
  print('UTF8 data starts at: $utf8Start');
  print('First 50 bytes of UTF8: ${bytes.sublist(utf8Start, utf8Start + 50)}');
  
  // Read first few names
  print('\nFirst $count names:');
  for (int i = 0; i < count; i++) {
    final start = utf8Start + offsets[i];
    final end = utf8Start + offsets[i + 1];
    final nameBytes = bytes.sublist(start, end);
    final name = String.fromCharCodes(nameBytes);
    print('  [$i]: "$name"');
  }
  
  // Now let's understand the canonical names structure better
  // The canonical names in Kernel format have:
  // - parent reference
  // - name string reference
  // 
  // But the format we're seeing looks like a simple string table
  // Let's check if this IS the string table
  
  print('\n=== Understanding the structure ===');
  // The component index fields from end:
  // componentFileSize (8159840)
  // libraryCount (21)
  // libraryOffsets[22] 
  // nnbdMode (3)
  // mainMethodRef (8159703)
  // startOfComponentIndex (7943028)
  // stringTable (7943024)
  // metadataMappings (7943024)
  // metadataPayloads (7808116)
  // canonicalNames (7795604)
  // constantTableIndex (7764937)
  // constantTable (3645130)
  // sourceTable (0)
  
  // So 7795604 IS the canonical names offset, not the string table
  // The string table is at 7943024
  
  print('\n=== String Table at 7943024 ===');
  final strOffset = 7943024;
  print('Bytes: ${bytes.sublist(strOffset, strOffset + 50)}');
  final strCount = data.getUint32(strOffset, Endian.big);
  print('String count: $strCount');
  // Seems to be 0 - empty string table
  
  // So the canonical names are NOT at 7795604?
  // Let's look at constantTableIndex (7764937)
  print('\n=== Constant Table Index at 7764937 ===');
  print('Bytes: ${bytes.sublist(7764937, 7764987)}');
  
  // metadataPayloads (7808116)
  print('\n=== Metadata Payloads at 7808116 ===');
  print('Bytes: ${bytes.sublist(7808116, 7808166)}');
  
  // Look at data between canonical names offset and metadata payloads
  print('\n=== Data range 7795604 to 7808116 ===');
  print('Size: ${7808116 - 7795604} bytes');
  
  // That's 12512 bytes for 2 strings? That can't be right
  // Let me re-examine the canonical names structure
  
  // Actually the format might be:
  // For canonical names table:
  // - numNames (UInt32)
  // - For each name: 
  //   - parent index offset table? or data directly?
  
  // Let's see what 2 means here
  // If count=2, and we have 3 offsets, then:
  // offsets = [4, 16, 19] -> strings of length 12 and 3
  
  final cn0Start = utf8Start + offsets[0];
  final cn0End = utf8Start + offsets[1];
  final cn1Start = utf8Start + offsets[1];
  final cn1End = utf8Start + offsets[2];
  
  print('\nString 0: offset ${offsets[0]} to ${offsets[1]} = ${bytes.sublist(cn0Start, cn0End)}');
  print('As text: "${String.fromCharCodes(bytes.sublist(cn0Start, cn0End))}"');
  print('String 1: offset ${offsets[1]} to ${offsets[2]} = ${bytes.sublist(cn1Start, cn1End)}');
  print('As text: "${String.fromCharCodes(bytes.sublist(cn1Start, cn1End))}"');
}
