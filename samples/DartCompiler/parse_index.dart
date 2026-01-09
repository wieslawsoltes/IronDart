import 'dart:io';
import 'dart:typed_data';

void main() async {
  final file = File('hello.dill');
  final bytes = await file.readAsBytes();
  final len = bytes.length;
  
  print('File length: $len');
  
  // Last 4 bytes - library count (little endian in Dart Kernel format)
  int libraryCount = readUint32LE(bytes, len - 4);
  print('Library count: $libraryCount');
  
  // Read library offsets array (little-endian, backwards from end)
  int pos = len - 8; // start before library count
  List<int> libraryOffsets = [];
  for (int i = 0; i <= libraryCount; i++) {
    libraryOffsets.insert(0, readUint32LE(bytes, pos));
    pos -= 4;
  }
  print('Library offsets (${libraryOffsets.length} entries): $libraryOffsets');
  print('Last library offset: ${libraryOffsets.last}');
  
  // Now read fixed-size component index fields before library offsets
  // According to Dart Kernel binary format (read from end):
  // - libraryCount (uint32)
  // - libraryOffsets[libraryCount+1] (uint32 array)
  // Before that: metadata, various sizes
  
  print('\n=== Reading values before library offsets (at pos $pos) ===');
  for (int i = 0; i < 30; i++) {
    int val = readUint32LE(bytes, pos - i * 4);
    print('  [${pos - i * 4}]: $val (0x${val.toRadixString(16).padLeft(8, "0")})');
  }
  
  // According to Dart Kernel format, component index from end:
  // 1. libraryCount
  // 2. libraryOffsets[libraryCount+1]
  // 3. sourceTableCount
  // 4. sourceTableOffsets[sourceTableCount+1]
  // ...more fields
  
  // Let's look at what's before the library offsets
  int beforeLibraries = pos;
  print('\n=== Potential source table ===');
  int sourceTableCount = readUint32LE(bytes, beforeLibraries);
  print('Value at $beforeLibraries: $sourceTableCount (could be source table count or offset)');
  
  // Check if libraryOffsets[0] makes sense as an offset (first library starts there)
  print('\n=== Checking library start points ===');
  for (int i = 0; i < libraryOffsets.length && i < 5; i++) {
    int offset = libraryOffsets[i];
    if (offset > 0 && offset < len) {
      print('Library $i at offset $offset:');
      // Read first few bytes
      var snippet = bytes.sublist(offset, offset + 20 < len ? offset + 20 : len);
      print('  Bytes: $snippet');
      print('  Byte 0 (tag): ${bytes[offset]} (0x${bytes[offset].toRadixString(16)})');
    }
  }
  
  // Find "main" function name in canonical names
  print('\n=== Searching for "main" ===');
  String mainStr = 'main';
  for (int i = 0; i < len - mainStr.length; i++) {
    if (bytes[i] == mainStr.codeUnits[0] &&
        bytes[i+1] == mainStr.codeUnits[1] &&
        bytes[i+2] == mainStr.codeUnits[2] &&
        bytes[i+3] == mainStr.codeUnits[3]) {
      // Check if preceded by length byte = 4
      if (i > 0 && bytes[i-1] == 4) {
        print('Found "main" at $i with length prefix');
        // Show context
        int start = i - 20 > 0 ? i - 20 : 0;
        print('  Context: ${safeString(bytes, start, i + 10)}');
      }
    }
  }
  
  // Find "print" 
  print('\n=== Searching for "print" ===');
  String printStr = 'print';
  for (int i = 0; i < len - printStr.length; i++) {
    if (bytes[i] == printStr.codeUnits[0] &&
        bytes[i+1] == printStr.codeUnits[1] &&
        bytes[i+2] == printStr.codeUnits[2] &&
        bytes[i+3] == printStr.codeUnits[3] &&
        bytes[i+4] == printStr.codeUnits[4]) {
      if (i > 0 && bytes[i-1] == 5) {
        print('Found "print" at $i with length prefix');
      }
    }
  }
  
  // Find start of canonical names table by looking for pattern
  // Canonical names: count followed by name entries
  print('\n=== Looking for canonical names table ===');
  // Look for "dart:" near canonical names
  for (int i = 3640000; i < 3660000 && i < len - 10; i++) {
    if (bytes[i] == 100 && bytes[i+1] == 97 && bytes[i+2] == 114 && bytes[i+3] == 116 && bytes[i+4] == 58) {
      // Found "dart:"
      print('Found "dart:" at $i');
      print('  Before: byte=${bytes[i-1]}');
      int start = i - 10 > 0 ? i - 10 : 0;
      print('  Context: ${safeString(bytes, start, i + 20)}');
      break;
    }
  }
  
  // Try to read using UInt30 encoding
  print('\n=== Reading with UInt30 encoding ===');
  
  // Header is 18 bytes: magic(4) + version(4) + sdkHash(10)
  int offset = 18;
  
  // Try to read problems as list
  print('At offset $offset:');
  var result = readUInt30(bytes, offset);
  print('  First UInt30: ${result.value}');
  
  // Dump header and first section
  print('\n=== First 100 bytes ===');
  for (int i = 0; i < 100; i += 10) {
    print('  [$i]: ${bytes.sublist(i, i+10)}');
  }
}

int readUint32LE(Uint8List bytes, int offset) {
  return bytes[offset] | (bytes[offset+1] << 8) | (bytes[offset+2] << 16) | (bytes[offset+3] << 24);
}

({int value, int bytesRead}) readUInt30(Uint8List bytes, int offset) {
  int b = bytes[offset];
  if ((b & 0x80) == 0) {
    // 1 byte
    return (value: b, bytesRead: 1);
  } else if ((b & 0xC0) == 0x80) {
    // 2 bytes
    return (value: ((b & 0x3F) << 8) | bytes[offset + 1], bytesRead: 2);
  } else {
    // 4 bytes
    return (value: ((b & 0x3F) << 24) | (bytes[offset+1] << 16) | (bytes[offset+2] << 8) | bytes[offset+3], bytesRead: 4);
  }
}

String safeString(Uint8List bytes, int start, int end) {
  return String.fromCharCodes(bytes.sublist(start, end).map((b) => b >= 32 && b < 127 ? b : 46));
}
