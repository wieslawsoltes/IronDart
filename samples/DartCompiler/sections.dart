import 'dart:io';
import 'dart:typed_data';

void main() async {
  final file = File('hello.dill');
  final bytes = await file.readAsBytes();
  final len = bytes.length;
  
  // Key offsets from previous analysis
  int endOfLibraries = 3645130;
  int sourceTableStart = 7943024;
  int componentIndexStart = 8159708; // approximate
  
  print('=== Section boundaries ===');
  print('Libraries: 19 - $endOfLibraries');
  print('After libraries: $endOfLibraries - $sourceTableStart');
  print('Source table: $sourceTableStart - ${len - 200} (approx)');
  print('Component index: ~${len - 200} - $len');
  
  // What's after libraries?
  print('\n=== Section after libraries ===');
  
  // Read first few hundred bytes after libraries
  int pos = endOfLibraries;
  
  // Try to parse as URI table
  print('\nReading URI count...');
  var uriCount = readUInt30(bytes, pos);
  print('URI count (UInt30): ${uriCount.value}, bytes: ${uriCount.bytesRead}');
  pos += uriCount.bytesRead;
  
  print('\nFirst few URIs:');
  for (int i = 0; i < 5 && i < uriCount.value; i++) {
    var strLen = readUInt30(bytes, pos);
    pos += strLen.bytesRead;
    if (strLen.value > 0 && pos + strLen.value <= len) {
      String uri = String.fromCharCodes(bytes.sublist(pos, pos + strLen.value));
      print('  URI $i (len=${strLen.value}): "$uri"');
      pos += strLen.value;
    } else {
      print('  URI $i: (empty or error, len=${strLen.value})');
    }
    if (i >= 3) break;
  }
  
  // The structure after libraries should be:
  // 1. URI table (file paths)
  // 2. Source code table (actual source text)
  // 3. Line starts table
  // 4. Constant table
  // 5. Canonical names table
  // 6. Metadata table
  // 7. String table
  // 8. Component index (at very end)
  
  // Let's find canonical names by searching backwards from source table
  print('\n=== Searching for canonical names ===');
  
  // Canonical names are before source table
  // Look for pattern: parent_index (UInt30) + name_bytes
  // Names like "dart:" "core" "print" "main"
  
  // Find first occurrence of "dart:core" with length prefix
  String searchFor = 'dart:core';
  for (int i = endOfLibraries; i < sourceTableStart; i++) {
    if (bytes[i] == searchFor.length) { // length prefix
      bool match = true;
      for (int j = 0; j < searchFor.length; j++) {
        if (bytes[i + 1 + j] != searchFor.codeUnits[j]) {
          match = false;
          break;
        }
      }
      if (match) {
        print('Found "dart:core" at offset ${i+1}');
        print('  Context: ${safeString(bytes, i - 10, i + 20)}');
        
        // This is in canonical names table
        // Find the start by looking for count
        print('\n  Looking backwards for table start...');
        for (int k = i - 1; k > endOfLibraries + 10000; k--) {
          // Canonical names start with count
          var countMaybe = readUInt30(bytes, k);
          // Expect count > 1000 (many canonical names in SDK)
          if (countMaybe.value > 5000 && countMaybe.value < 100000) {
            print('  Possible canonical names table start at $k with count ${countMaybe.value}');
          }
        }
        break;
      }
    }
  }
  
  // Let's look for the constant table marker
  print('\n=== Looking for constant table ===');
  // Constants are stored with tags
  // Let's find typical constant values like integer 0
  
  // Actually let's parse from libraryOffsets[last] = end of libraries
  print('\n=== Parsing section by section ===');
  pos = endOfLibraries;
  
  // According to Dart Kernel format:
  // After libraries: UriTable, SourceTable, ConstantTable, CanonicalNamesTable, MetadataMappings, StringTable
  
  // Let's try to read bytes at specific positions
  print('\nBytes at end of libraries ($endOfLibraries):');
  for (int i = 0; i < 50; i += 10) {
    print('  ${endOfLibraries + i}: ${bytes.sublist(endOfLibraries + i, endOfLibraries + i + 10)}');
  }
  
  // The first bytes show: [0, 0, 0, 247, 75, ...] = UInt32 = 63819 or UInt30 = 0 + 0 + 0 + 247 
  // 247 in UInt30 with top bit set: ((247 & 0x3F) << 8) | 75 = (55 << 8) | 75 = 14155
  // But 247 has both high bits: 0xF7 = 11110111, means 4-byte UInt30: 
  // Actually for UInt30: if high 2 bits are 11, then 4 bytes
  
  print('\nParsing with UInt30:');
  pos = endOfLibraries;
  var v1 = readUInt30(bytes, pos);
  print('  Value 1: ${v1.value} (${v1.bytesRead} bytes)');
  pos += v1.bytesRead;
  var v2 = readUInt30(bytes, pos);
  print('  Value 2: ${v2.value} (${v2.bytesRead} bytes)');
  
  // Actually the 0 0 0 looks like a UInt32 header
  // The value 63819 (0xF94B) could be a size
  print('\nAs UInt32 BE: ${readUint32BE(bytes, endOfLibraries)}');
  
  // Check if it's a simple count for URI table
  pos = endOfLibraries;
  int possibleCount = readUint32BE(bytes, pos);
  print('Possible URI count (UInt32BE): $possibleCount');
  
  // 63819 would be way too many URIs, so probably UInt30
  // Let's just dump some strings
  print('\n=== Readable strings after libraries ===');
  int stringStart = endOfLibraries + 4;
  for (int i = 0; i < 500 && stringStart + i < sourceTableStart; i++) {
    if (bytes[stringStart + i] == 102 && // 'f'
        bytes[stringStart + i + 1] == 105 && // 'i'
        bytes[stringStart + i + 2] == 108 && // 'l'
        bytes[stringStart + i + 3] == 101) { // 'e'
      print('Found "file" at ${stringStart + i}');
      print('String: ${safeString(bytes, stringStart + i, stringStart + i + 100)}');
      break;
    }
  }
}

int readUint32BE(Uint8List bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset+1] << 16) | (bytes[offset+2] << 8) | bytes[offset+3];
}

({int value, int bytesRead}) readUInt30(Uint8List bytes, int offset) {
  int b = bytes[offset];
  if ((b & 0x80) == 0) {
    return (value: b, bytesRead: 1);
  } else if ((b & 0xC0) == 0x80) {
    return (value: ((b & 0x3F) << 8) | bytes[offset + 1], bytesRead: 2);
  } else {
    return (value: ((b & 0x3F) << 24) | (bytes[offset+1] << 16) | (bytes[offset+2] << 8) | bytes[offset+3], bytesRead: 4);
  }
}

String safeString(Uint8List bytes, int start, int end) {
  return String.fromCharCodes(bytes.sublist(start, end).map((b) => b >= 32 && b < 127 ? b : 46));
}
