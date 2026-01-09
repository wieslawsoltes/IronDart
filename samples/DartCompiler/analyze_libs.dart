import 'dart:io';
import 'dart:typed_data';

void main() {
  final file = File('hello.dill');
  final bytes = file.readAsBytesSync();
  final size = bytes.length;
  final data = ByteData.sublistView(Uint8List.fromList(bytes));
  
  print('=== File Structure ===');
  print('File size: $size');
  
  // Magic number (4 bytes)
  print('\n=== Header ===');
  final magic = data.getUint32(0, Endian.big);
  print('Magic: 0x${magic.toRadixString(16)}');
  
  // Version (4 bytes)
  final version = data.getUint32(4, Endian.big);
  print('Version: $version');
  
  // SDK hash (10 bytes UTF8, null terminated)
  final sdkHash = String.fromCharCodes(bytes.sublist(8, 18));
  print('SDK Hash: "$sdkHash"');
  
  // Libraries start after header (18 bytes typically)
  // Let's read component index to get library offsets
  int pos = size - 4;
  final componentFileSize = data.getUint32(pos, Endian.big);
  pos -= 4;
  final libraryCount = data.getUint32(pos, Endian.big);
  print('\nLibrary count: $libraryCount');
  
  // Read library offsets
  pos -= 4 * (libraryCount + 1);
  final libraryOffsets = <int>[];
  for (int i = 0; i <= libraryCount; i++) {
    libraryOffsets.add(data.getUint32(pos + i * 4, Endian.big));
  }
  
  print('Library offsets: ${libraryOffsets.take(5).toList()}...');
  print('First library at: ${libraryOffsets[0]}');
  print('Last library ends at: ${libraryOffsets.last}');
  
  // Read first few bytes of each library
  print('\n=== Library Analysis ===');
  for (int i = 0; i < libraryCount; i++) {
    final libStart = libraryOffsets[i];
    final libEnd = libraryOffsets[i + 1];
    print('\nLibrary $i: offset $libStart to $libEnd (${libEnd - libStart} bytes)');
    
    // Read library structure
    int libPos = libStart;
    
    // Library tag
    final tag = bytes[libPos];
    libPos++;
    print('  Tag: $tag (0x${tag.toRadixString(16)})');
    
    // If this looks like a library, parse it
    if (tag == 2) { // Library tag
      // Flags
      final flags = bytes[libPos];
      libPos++;
      print('  Flags: $flags');
      
      // Language version major
      final langMajor = readUInt30(bytes, libPos);
      libPos += uInt30Size(bytes, libPos);
      print('  Language major: $langMajor');
      
      // Language version minor
      final langMinor = readUInt30(bytes, libPos);
      libPos += uInt30Size(bytes, libPos);
      print('  Language minor: $langMinor');
      
      // Canonical name reference
      final canonName = readUInt30(bytes, libPos);
      libPos += uInt30Size(bytes, libPos);
      print('  Canonical name ref: $canonName');
      
      // Name (StringReference - inline string)
      // Try reading as length-prefixed UTF8
      final nameLen = readUInt30(bytes, libPos);
      libPos += uInt30Size(bytes, libPos);
      if (nameLen > 0 && nameLen < 200) {
        final name = String.fromCharCodes(bytes.sublist(libPos, libPos + nameLen));
        print('  Name: "$name"');
        libPos += nameLen;
      } else {
        print('  Name len: $nameLen');
      }
      
      // FileUri (StringReference)
      final uriLen = readUInt30(bytes, libPos);
      libPos += uInt30Size(bytes, libPos);
      if (uriLen > 0 && uriLen < 500) {
        final uri = String.fromCharCodes(bytes.sublist(libPos, libPos + uriLen));
        print('  URI: "${uri.length > 60 ? uri.substring(0,60)+"..." : uri}"');
        libPos += uriLen;
      } else {
        print('  URI len: $uriLen');
      }
    }
    
    if (i >= 2) {
      print('  ... (stopping at library 2)');
      break;
    }
  }
  
  // Look at the last library (user code)
  print('\n=== User Library (last) ===');
  final userLibStart = libraryOffsets[libraryCount - 1];
  final userLibEnd = libraryOffsets[libraryCount];
  print('Offset: $userLibStart to $userLibEnd (${userLibEnd - userLibStart} bytes)');
  
  int ulPos = userLibStart;
  final utag = bytes[ulPos++];
  print('Tag: $utag');
  
  // Read raw bytes
  print('First 50 bytes: ${bytes.sublist(userLibStart, userLibStart + 50)}');
  
  // Look for "main" in this library
  final mainStr = 'main'.codeUnits;
  for (int i = userLibStart; i < userLibEnd - mainStr.length; i++) {
    bool found = true;
    for (int j = 0; j < mainStr.length; j++) {
      if (bytes[i + j] != mainStr[j]) {
        found = false;
        break;
      }
    }
    if (found) {
      print('Found "main" at offset ${i - userLibStart} relative to library start');
      print('Context: ${bytes.sublist(i - 5, i + 15)}');
      break;
    }
  }
}

int readUInt30(List<int> bytes, int pos) {
  int byte1 = bytes[pos];
  if (byte1 < 0x80) {
    return byte1;
  } else if (byte1 < 0xC0) {
    return ((byte1 & 0x3F) << 8) | bytes[pos + 1];
  } else {
    return ((byte1 & 0x3F) << 24) | 
           (bytes[pos + 1] << 16) | 
           (bytes[pos + 2] << 8) | 
           bytes[pos + 3];
  }
}

int uInt30Size(List<int> bytes, int pos) {
  int byte1 = bytes[pos];
  if (byte1 < 0x80) return 1;
  if (byte1 < 0xC0) return 2;
  return 4;
}
