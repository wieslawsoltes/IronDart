import 'dart:io';
import 'dart:typed_data';

void main() async {
  final file = File('hello.dill');
  final bytes = await file.readAsBytes();
  final len = bytes.length;
  
  // Key offsets from component index
  var offsets = {
    'End of libs': 3645130,
    'Offset A': 7764937,
    'Offset B': 7795604, 
    'Offset C': 7808116,
    'Offset D': 7943024,
    'Offset E': 7943028,
    'Offset F': 8159703,
  };
  
  for (var entry in offsets.entries) {
    int off = entry.value;
    print('\n=== ${entry.key} (offset $off) ===');
    if (off < len - 50) {
      print('Bytes: ${bytes.sublist(off, off + 50)}');
      print('As text: "${safeString(bytes, off, off + 50)}"');
    }
  }
  
  // Try to find canonical names by looking for "dart:core" with length prefix
  print('\n=== Searching for "dart:core" ===');
  String search = 'dart:core';
  for (int i = 3640000; i < 8000000 && i < len - search.length; i++) {
    bool match = true;
    for (int j = 0; j < search.length; j++) {
      if (bytes[i + j] != search.codeUnits[j]) {
        match = false;
        break;
      }
    }
    if (match) {
      print('Found at offset $i');
      if (i > 0) {
        print('  Byte before: ${bytes[i - 1]}');
        // Check if byte before is length (9 for "dart:core")
        if (bytes[i - 1] == 9) {
          print('  ✓ Length prefix matches!');
          // Look backwards for parent index
          print('  Previous 20 bytes: ${bytes.sublist(i - 20, i)}');
        }
      }
      break;
    }
  }
  
  // Check the format at librariesEnd (3645130)
  // According to Dart Kernel format:
  // After libraries comes: UriTable
  // UriTable format: [count:UInt30] then for each: [uri:UInt30 stringRef]
  
  print('\n=== Parsing section at 3645130 ===');
  int pos = 3645130;
  
  // The [0,0,0,247] might be a different section marker
  // Let's check if there's a tag byte or something
  print('First bytes: ${bytes.sublist(pos, pos + 10)}');
  
  // Actually, looking at standard Kernel format:
  // The URI table stores indices into the string table
  // Source table stores actual source code
  
  // Let's try: maybe the first 4 bytes encode size/count as UInt32BE
  int sizeOrCount = readUint32BE(bytes, pos);
  print('UInt32BE at $pos: $sizeOrCount');
  
  // Then try parsing as string with UInt30 length  
  int strLen = bytes[pos + 4]; // First UInt30 after the count
  print('First byte after (length?): $strLen');
  
  if (strLen > 0 && strLen < 200) {
    String str = String.fromCharCodes(bytes.sublist(pos + 5, pos + 5 + strLen));
    print('String ($strLen chars): "$str"');
  }
  
  // This structure looks like:
  // 4 bytes: some count/size
  // Then repeated: UInt30 length + UTF8 string
  
  // Let's parse as list of strings
  print('\n=== Parsing as string list ===');
  pos = 3645130 + 4; // Skip the 4-byte header
  for (int i = 0; i < 5; i++) {
    int strLen = bytes[pos];
    if (strLen > 0 && strLen < 200 && pos + 1 + strLen <= len) {
      String str = String.fromCharCodes(bytes.sublist(pos + 1, pos + 1 + strLen));
      print('String $i (len=$strLen): "$str"');
      pos += 1 + strLen;
    } else {
      print('String $i: invalid length $strLen at pos $pos');
      break;
    }
  }
}

int readUint32BE(Uint8List bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset+1] << 16) | (bytes[offset+2] << 8) | bytes[offset+3];
}

String safeString(Uint8List bytes, int start, int end) {
  return String.fromCharCodes(bytes.sublist(start, end).map((b) => b >= 32 && b < 127 ? b : 46));
}
