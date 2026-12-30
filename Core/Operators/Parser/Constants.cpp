#include <iostream>
#include <string>
#include <algorithm>
#include <vector>
#include <cctype>
#include <sstream>

template<typename T>
void split(const std::string &s, char delim, T result)
{
	std::stringstream ss(s);
	std::string item;
	while (std::getline(ss, item, delim)) *(result++) = item;
}

std::vector<std::string> split(const std::string &s, char delim)
{
	std::vector<std::string> elems;
	split(s, delim, std::back_inserter(elems));
	return elems;
}

std::string remove_spaces(const std::string &s)
{
	std::string result;
	for (auto ch : s)
	{
		if (!std::isspace(static_cast<unsigned char>(ch)))
			result.push_back(ch);
	}
	
	return result;
}

std::string remove_comment(const std::string &s)
{
	return s.substr(0, s.find('#'));
}

int main()
{
	std::string raw = R"%( <YOUR-TEXT-HERE> )%";

	std::string out;

	std::vector<std::string> lines = split(raw, '\n');
	for (const auto &line : lines)
	{
		const auto clear = remove_spaces(remove_comment(line));
		const auto eq_pos = clear.find('=');
		if (eq_pos == std::string::npos)
			continue;
		
		const auto constant_name = clear.substr(0, eq_pos);
		const auto constant_value = clear.substr(eq_pos + 1);
		
		out += "case " + constant_value + ": writer.Write(\"" + constant_name + "\"u8); break;\n";
	}
	
	std::cout << out;
	
	return 0;
}